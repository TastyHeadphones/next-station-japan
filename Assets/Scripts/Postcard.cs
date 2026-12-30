using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Shiosai
{
    // A caption is fixed at shutter time. It contains no lobby data, player names,
    // wall-clock time, free text or platform identifiers.
    public readonly struct Postmark
    {
        public readonly string Place,Roman,Route,Service,Time;
        public readonly int Colour,Die;
        public readonly bool Together;
        Postmark(string name,string roman,string route,string service,int colour,string time,int die,bool together=false)
        {
            Place=name;Roman=roman;Route=route;Service=service;Colour=colour;Time=time;Die=die;
            Together=together;
        }

        public static Postmark Tokyo(TokyoTrip trip,string time,bool portrait=false,bool arrival=false)
        {
            var l=trip.Line;
            bool running=trip.Moving && trip.Riding && trip.Target>=0;
            var s=trip.Stop;
            int plate=s.Name switch {
                "東京"=>1,"新宿"=>8,"御茶ノ水"=>10,"新橋"=>12,"銀座"=>13,
                "赤坂見附"=>14,"四ツ谷"=>15,"大手町"=>l.Code switch {"M"=>0,"C"=>3,"T"=>2,_=>4},
                _=>l.National?2:0
            };
            return new(s.Name+(running?" → "+trip.Next.Name:""),
                s.Roman+(running?" → "+trip.Next.Roman:""),l.Name,l.Roman,l.Colour,time,plate,
                trip.Shared && (trip.Riding?portrait && trip.Seated:arrival));
        }

        public static Postmark Shiosai(int station,bool aboard,Line.State train,string time)
        {
            bool moving=aboard && !train.Stopped;
            int from=aboard?train.Trip.From:station,to=train.Trip.To;
            return new(Line.Kanji[from]+(moving?" → "+Line.Kanji[to]:""),
                Line.Names[from]+(moving?" → "+Line.Names[to]:""),"潮彩線","Shiosai",0x157978,time,-1);
        }
    }

    // Unity's readback, the ink stamp and the encoder are bottom-up. All layout
    // coordinates below are measured down from the top of the paper.
    public sealed class Postcard
    {
        public const int Width=1920, Height=1280, WindowWidth=1856, WindowHeight=1044;
        const int Padding=32, Black=0x202b28, Red=0xb03021, Slate=0x4b5953;
        const int Cell=64, Area=Cell*Cell;
        readonly Dictionary<char,byte[]> letters=new();

        public Postcard(byte[] compressed)
        {
            using var stream=new GZipStream(new MemoryStream(compressed),CompressionMode.Decompress);
            using var reader=new BinaryReader(stream);
            int low;
            while((low=stream.ReadByte())>=0)
            {
                var key=(char)(low+256*reader.ReadByte());
                byte[] glyph=reader.ReadBytes(1+Area);
                if(glyph.Length!=1+Area || glyph[0]==0)throw new InvalidDataException("Postmark type");
                letters.Add(key,glyph);
            }
        }

        public bool Supports(string text)
        {
            foreach(char c in text)if(!letters.ContainsKey(c))return false;
            return true;
        }

        static void Ink(Color32[] paper,int x,int y,int colour,int opacity=255)
        {
            if((uint)x>=Width || (uint)y>=Height || opacity==0)return;
            ref Color32 p=ref paper[(Height-1-y)*Width+x];
            int keep=255-opacity;
            p.r=(byte)((p.r*keep+(colour>>16)*opacity)/255);
            p.g=(byte)((p.g*keep+((colour>>8)&255)*opacity)/255);
            p.b=(byte)((p.b*keep+(colour&255)*opacity)/255);
        }

        void Type(Color32[] pixels,string text,int left,int middle,int span,int size,int colour,int tracking=1)
        {
            float length=10;
            foreach(char c in text)length+=letters[c][0]+tracking;
            float factor=Math.Min(size/(float)Cell,span/length);
            int side=(int)Math.Round(Cell*factor);
            float x=left-5*factor;
            foreach(char c in text)
            {
                byte[] letter=letters[c];
                for(int row=0;row<side;row++)
                for(int col=0;col<side;col++)
                {
                    // Four samples preserve thin ink strokes on the small romanisation.
                    int alpha=0;
                    for(int j=0;j<2;j++)
                    for(int i=0;i<2;i++)
                        alpha+=letter[1+((row*4+1+2*j)*16/side)*Cell+(col*4+1+2*i)*16/side];
                    Ink(pixels,(int)Math.Round(x)+col,middle-side/2+row,colour,alpha/4);
                }
                x+=factor*(letter[0]+tracking);
            }
        }

        public Color32[] Print(Color32[] photo,Postmark label,bool flip=false)
        {
            if(photo==null || photo.Length!=WindowWidth*WindowHeight)
                throw new ArgumentException("Expected a full camera frame",nameof(photo));
            var pixels=new Color32[Width*Height];
            uint seed=321;
            for(int row=0;row<Height;row++)
            {
                int dest=(Height-1-row)*Width;
                bool window=row>=Padding && row<Padding+WindowHeight;
                if(window)
                {
                    int src=flip?row-Padding:WindowHeight-1-(row-Padding);
                    Array.Copy(photo,src*WindowWidth,pixels,dest+Padding,WindowWidth);
                    for(int i=0;i<WindowWidth;i++)pixels[dest+Padding+i].a=255;
                }
                for(int x=0;x<Width;x++)
                {
                    if(window && x==Padding)x+=WindowWidth;
                    seed=unchecked(seed*1664525+1013904223);
                    int v=(int)(seed>>29);
                    pixels[dest+x]=new Color32((byte)(249-v),(byte)(244-v),(byte)(228-v),255);
                }
            }
            for(int y=1110;y<1246;y++)
            {
                for(int x=38;x<53;x++)Ink(pixels,x,y,label.Colour);
                for(int x=1136;x<1139;x++)Ink(pixels,x,y,0xc4bcaa);
            }
            Type(pixels,label.Place,81,1142,1012,86,Black,2);
            Type(pixels,label.Roman,84,1216,1010,51,Slate);
            int span=label.Together?330:470;
            Type(pixels,label.Route,1186,1120,span,46,Black,3);
            Type(pixels,label.Service,1187,1170,span-5,38,Slate);
            Type(pixels,label.Time,1185,1221,466,46,Red,6);

            var seal=label.Die<0?StationDie.Seaside():StationDie.Impression(label.Die);
            Stamp(pixels,seal,1700,1265,176,Red);
            if(label.Together)Stamp(pixels,StationDie.Companions(),1539,1256,150,0x12695f);
            return pixels;
        }

        static void Stamp(Color32[] pixels,byte[] seal,int left,int bottom,int side,int colour)
        {
            for(int y=0;y<side;y++)
            for(int x=0;x<side;x++)
            {
                int sum=0;
                for(int dy=0;dy<3;dy++)
                for(int dx=0;dx<3;dx++)
                {
                    int ix=(3*x+dx)*StationDie.Side/(3*side);
                    int iy=(3*y+dy)*StationDie.Side/(3*side);
                    sum+=seal[iy*StationDie.Side+ix];
                }
                Ink(pixels,x+left,bottom-y,colour,sum/9);
            }
        }

        public byte[] Develop(Color32[] photo,Postmark label,bool flip=false)=>
            ImageConversion.EncodeArrayToPNG(Print(photo,label,flip),GraphicsFormat.R8G8B8A8_UNorm,Width,Height);
    }
}
