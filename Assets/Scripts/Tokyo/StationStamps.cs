using System;
using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed partial class Journey
    {
        readonly Texture2D[] inkStamps=new Texture2D[TransferTickets.Total];

        void InkStamp(int index,float x,float y,float size,int ink)
        {
            if(Event.current.type!=EventType.Repaint || size<=0 || (uint)index>=(uint)inkStamps.Length)return;
            var mask=inkStamps[index];
            if(!mask)
            {
                const int n=StationDie.Side;
                byte[] alpha=StationDie.Impression(index);
                var pixels=new Color32[n*n];
                for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,alpha[i]);
                mask=new Texture2D(n,n,TextureFormat.RGBA32,true){
                    name="Railway stamp "+index,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
                };
                mask.SetPixels32(pixels);
                mask.Apply(true,true);
                inkStamps[index]=mask;
            }
            GUI.DrawTexture(R(x,y,size,size),mask,ScaleMode.StretchToFill,true,0,((Color)Paint(ink)).linear,0,0);
        }

        void DisposeInkStamps()
        {
            foreach(var stamp in inkStamps)if(stamp)Destroy(stamp);
        }
    }

    // Original one-colour printing plates. All dimensions are in a 256-unit
    // circle with its origin at the centre. Positive y runs down the paper.
    public sealed class StationDie
    {
        public const int Side=512;
        const int Half=Side/2;
        const double Rad=Math.PI/180;
        readonly byte[] plate=new byte[Side*Side];
        bool cut;

        // Horizontal spans in the 2x raster, stored bottom-up for Texture2D.
        void Span(int y,double a,double b)
        {
            int first=Math.Max(-Half,(int)Math.Ceiling(a-.5));
            int end=Math.Min(Half,(int)Math.Ceiling(b-.5));
            if(first>=end)return;
            int start=(Half-1-y)*Side+Half+first;
            byte value=cut?(byte)0:(byte)255;
            for(int i=0;i<end-first;i++)plate[start+i]=value;
        }

        void Disc(double x,double y,double r)
        {
            x*=2;y*=2;r*=2;
            int last=Math.Min(Half,(int)Math.Ceiling(y+r-.5));
            for(int row=Math.Max(-Half,(int)Math.Ceiling(y-r-.5));row<last;row++)
            {
                double dy=row+.5-y;
                double dx=Math.Sqrt(Math.Max(0,r*r-dy*dy));
                Span(row,x-dx,x+dx);
            }
        }

        void Ring(double x,double y,double r,double width)
        {
            Disc(x,y,r+width/2);
            cut=!cut;Disc(x,y,r-width/2);cut=!cut;
        }

        void Block(double x,double y,double w,double h)
        {
            int last=Math.Min(Half,(int)Math.Ceiling(2*(y+h)-.5));
            for(int row=Math.Max(-Half,(int)Math.Ceiling(2*y-.5));row<last;row++)
                Span(row,2*x,2*(x+w));
        }

        void Shape(params double[] points)
        {
            var hits=new double[points.Length/2];
            double top=128,bottom=-128;
            for(int i=1;i<points.Length;i+=2){top=Math.Min(top,points[i]);bottom=Math.Max(bottom,points[i]);}
            for(int row=(int)Math.Ceiling(2*top-.5);row<2*bottom-.5;row++)
            {
                int count=0;
                double y=(row+.5)/2;
                for(int i=0,j=points.Length-2;i<points.Length;j=i,i+=2)
                {
                    double y1=points[j+1],y2=points[i+1];
                    if((y1>y)==(y2>y))continue;
                    hits[count++]=points[j]+(y-y1)*(points[i]-points[j])/(y2-y1);
                }
                Array.Sort(hits,0,count);
                for(int i=1;i<count;i+=2)Span(row,2*hits[i-1],2*hits[i]);
            }
        }

        void Line(double w,params double[] p)
        {
            double r=w/2;
            Disc(p[0],p[1],r);
            for(int i=2;i<p.Length;i+=2)
            {
                double x=p[i-2],y=p[i-1],u=p[i],v=p[i+1];
                if(x==u)Block(x-r,Math.Min(y,v),w,Math.Abs(v-y));
                else if(y==v)Block(Math.Min(x,u),y-r,Math.Abs(u-x),w);
                else
                {
                    double a=u-x,b=v-y,s=r/Math.Sqrt(a*a+b*b);
                    Shape(x+b*s,y-a*s,u+b*s,v-a*s,u-b*s,v+a*s,x-b*s,y+a*s);
                }
                Disc(u,v,r);
            }
        }

        // Rotate hand-drawn seal characters around the rim.
        void Glyph(char letter,double angle,bool lower=false)
        {
            double a=angle*Rad,c=Math.Cos(a),s=Math.Sin(a),d=lower?104:-104;
            void G(params double[] p)
            {
                for(int i=0;i<p.Length;i+=2)
                {
                    double x=(p[i]-5)*2.12,y=(p[i+1]-5)*2.12+d;
                    p[i]=x*c-y*s;p[i+1]=x*s+y*c;
                }
                Line(lower?4.1:2.4,p);
            }
            switch(letter)
            {
                case '東':
                    G(0,1,10,1);G(5,0,5,10);G(1,3,9,3,9,7,1,7,1,3);G(1,5,9,5);
                    G(0,10,4,7);G(6,7,10,10);break;
                case '京':
                    G(5,0,5,1);G(0,1.5,10,1.5);G(1.5,3.5,8.5,3.5,8.5,6,1.5,6,1.5,3.5);
                    G(5,6,5,10,4,10);G(2,7.5,0,9.5);G(8,7.5,10,9.5);break;
                case '乗':
                    G(1,.9,9,0);G(0,2.6,10,2.6);G(2,2.6,2,6.4);G(8,2.6,8,6.4);
                    G(1,4.5,9,4.5);G(0,6.4,10,6.4);G(5,1,5,10);G(0,10,5,6.4,10,10);break;
                case '車':
                    G(5,0,5,10);G(0,1,10,1);G(1,3,9,3,9,7,1,7,1,3);G(1,5,9,5);G(0,9,10,9);break;
                case '記':
                    G(1,0,3,0);G(0,2,4,2);G(1,4,3,4);G(1,6,3,6);
                    G(.5,8,3.5,8,3.5,10,.5,10,.5,8);G(5.5,1,9,1,9,5,5.5,5,5.5,10,10,10,10,8);break;
                case '念':
                    G(0,3,5,0,10,3);G(3.5,3,6.5,3);G(2,5,8,5,7,7);
                    G(1,7,0,9);G(3,7,3,10,7,10,7.5,9);G(5,7,5.5,8);G(9,7,10,9);break;
                case '1':G(2,2,5,0,5,10);G(2,10,8,10);break;
                case '9':G(8,5,3,5,2,4,2,1,3,0,7,0,8,1,8,8,6,10,3,10);break;
                case '8':G(3,0,7,0,8,1,8,4,7,5,3,5,2,4,2,1,3,0);G(3,5,2,6,2,9,3,10,7,10,8,9,8,6,7,5);break;
                case '0':G(3,0,7,0,8,1,8,9,7,10,3,10,2,9,2,1,3,0);break;
            }
        }

        void Frame(bool coast)
        {
            cut=true;
            for(int row=-Half;row<Half;row++)
            {
                double y=row+.5,x=Math.Sqrt(Math.Max(0,176*176-y*y));
                Span(row,-Half,-x);Span(row,x,Half);
            }
            cut=false;
            // Concentric engraved rings without filling the artwork.
            for(int row=-Half;row<Half;row++)
            {
                double y=row+.5;
                void Rim(double inner,double outer)
                {
                    if(Math.Abs(y)>2*outer)return;
                    double x=Math.Sqrt(Math.Max(0,4*inner*inner-y*y)),u=Math.Sqrt(4*outer*outer-y*y);
                    Span(row,-u,-x);Span(row,x,u);
                }
                Rim(86,90);Rim(117,119);Rim(121,126);
            }
            string heading=coast?"乗車記念":"東京乗車記念",year="1980";
            for(int i=0;i<heading.Length;i++)Glyph(heading[i],(i-(heading.Length-1)*.5)*17);
            for(int i=0;i<year.Length;i++)Glyph(year[i],(1.5-i)*13,true);
            foreach(int side in new[]{-1,1})
            {
                for(int i=53;i<=150;i++)
                {
                    if(i>82 && i<102)continue;
                    double a=i*Rad;
                    Disc(104*Math.Sin(a)*side,-104*Math.Cos(a),i%10==0?3:1.6);
                }
                for(int i=0;i<5;i++)
                {
                    double a=i*Math.PI*.4;
                    Disc(side*104+7*Math.Sin(a),3-7*Math.Cos(a),5);
                }
                cut=true;Disc(side*104,3,3);cut=false;
            }
        }

        void Rails(double y)
        {
            int n=0;
            for(double t=y+6;t<95;t+=7+n++*2)
            {
                double w=26+(t-y)*.9;
                Line(4+n*.7,-w,t,w,t);
            }
            foreach(int s in new[]{-1,1})Line(7,s*16,y,s*(16+(.75*(94-y))),94);
        }

        void Train()
        {
            for(int i=-5;i<=5;i++)
            {
                double a=i*Rad*16;
                Line(3.5,Math.Sin(a)*50,-Math.Cos(a)*50,Math.Sin(a)*91,-Math.Cos(a)*91);
            }
            Rails(45);
            cut=true;Block(-57,-49,114,96);cut=false;
            Shape(-52,37,-52,-35,-47,-48,-34,-55,34,-55,47,-48,52,-35,52,37,44,47,-44,47);
            Block(-36,43,15,10);Block(21,43,15,10);
            cut=true;
            Disc(0,-40,9);
            Block(-10,-25,20,32);
            Block(-52,13,104,6);Block(-52,22,104,2);
            Block(-10,34,20,7);
            foreach(int side in new[]{-1,1})
            {
                double x=side*30;
                Block(x-13,-44,26,9);
                Block(x-14,-25,28,32);
                Disc(x,34,6);
            }
            cut=false;Disc(0,-40,4);
            for(int i=-1;i<=1;i+=2)
            {
                double x=i*30;
                Line(4,x-10,-4,x+5,-20);
                Line(2,x+1,-5,x+11,-16);
            }
        }

        void Terminal()
        {
            Block(-94,31,188,13);Block(-75,48,150,5);Block(-59,57,118,3);
            Block(-93,-14,186,45);
            for(int i=-6;i<=6;i++)
            {
                cut=true;
                Block(i*13-4,-8,8,11);Block(i*13-4,9,8,17);
                cut=false;
            }
            foreach(int s in new[]{-1,1})
            {
                int x=s*53;
                Block(x-13,-26,26,59);
                Shape(x-18,-25,x-13,-41,x,-53,x+13,-41,x+18,-25);
                Line(3,x,-50,x,-60);
                cut=true;
                Block(x-16,-24,32,4);
                Line(2.5,x-8,-31,x,-45,x+8,-31);
                for(int i=-1;i<=1;i++)Block(x+i*7-2,-13,4,14);
                Disc(x,15,7);Block(x-7,15,14,16);
                cut=false;
            }
            Block(-25,-27,50,61);
            Shape(-33,-24,0,-61,33,-24);
            Line(4,0,-60,0,-76);
            Shape(1,-76,19,-72,1,-67);
            cut=true;
            Line(3,-23,-29,0,-54,23,-29);
            Disc(0,-35,6);
            Block(-28,-24,56,4);
            for(int i=-1;i<=1;i++)
            {
                int x=i*14;
                Block(x-4,-15,8,12);Disc(x,12,5);Block(x-5,12,10,21);
            }
            cut=false;
            Line(4,-93,-16,93,-16);Line(3,-93,5,93,5);
            Line(4,-33,36,33,36);
            Line(4,-35,67,35,67);
        }

        void Bridge()
        {
            Disc(36,-42,21);
            cut=true;Block(10,-39,53,4);Block(20,-31,38,5);cut=false;
            Line(3,-64,-49,-32,-49);Line(3,-30,-40,2,-40);
            Line(3,-58,-34,-26,-34);
            Block(-92,10,184,8);
            for(int i=-3;i<3;i++)
            {
                Block(i*30+2,-8,27,16);
                cut=true;
                for(int k=0;k<3;k++)Block(i*30+5+k*8,-5,5,6);
                cut=false;
            }
            Line(5,-88,9,-64,-13,-40,-24,-18,-28,18,-28,40,-24,64,-13,88,9);
            for(int i=-3;i<=3;i++)
            {
                double y=-29+i*i*2.6;
                Line(3,i*20,y,i*20,9);
                if(i<3)Line(3,i*20,y,i*20+20,9);
            }
            foreach(int s in new[]{-1,1})
            {
                Block(s*52-9,18,18,24);Block(s*52-13,37,26,6);
                Line(4,s*12,18,s*34,24,s*48,38);
            }
            for(int i=0;i<6;i++)
            {
                int w=70-6*i;
                Line(3,-w+8*(i%2),42+7*i,-w+23+i*4,42+7*i);
                Line(3,7*i-30,46+i*7,10+i*2,46+i*7);
                Line(3,w-8*(i%2),45+7*i,w-23-i*2,45+7*i);
            }
        }

        void Ginkgo()
        {
            // A split fan with radiating, forked veins and a curving stem.
            Shape(-9,38,-29,23,-60,20,-75,6,-72,-11,-64,-20,-61,-38,
                  -44,-42,-36,-56,-17,-62,-5,-53,3,-22,13,-52,28,-63,46,-52,
                  49,-38,63,-34,74,-16,72,-3,80,8,64,23,35,22,14,29);
            Line(7,-11,35,-11,48,-17,60,-38,72);
            cut=true;
            for(int i=-4;i<=4;i++)
            {
                int y=i==0?-11:-47+Math.Abs(i)*10;
                Line(3,-6+i*2,22,2+i*11,-4,4+i*16,y);
            }
            Line(3,-24,-7,-35,-34);Line(3,14,-4,29,-48);Line(3,-41,6,-62,10);
            Line(3,40,6,64,11);Line(3,-13,-17,-15,-48);
            cut=false;
            Line(3,-65,34,-36,34);Line(3,-59,43,-30,43);Line(3,11,62,55,62);
            Line(3,-4,72,29,72);
            Shape(15,54,20,39,41,32,47,39,36,41,31,51);
            Line(2,11,56,30,40);
        }

        void Tower()
        {
            Disc(-42,-34,21);
            cut=true;Block(-64,-31,50,4);Block(-65,-24,46,3);cut=false;
            Line(4,0,-85,0,-44);
            Shape(-4,-64,4,-64,9,-14,20,22,44,64,30,70,0,2,-30,70,-44,64,-20,22,-9,-14);
            Block(-10,-52,20,5);Block(-14,-22,28,9);Block(-21,10,42,10);
            for(int i=-1;i<=1;i++) {cut=true;Block(i*10-3,12,6,4);cut=false;}
            Line(3,-10,-13,12,7);Line(3,10,-13,-12,7);
            Line(4,-16,18,23,38);Line(4,16,18,-23,38);
            Line(4,-27,43,27,43);
            Line(3,32,-62,45,-62);Line(3,21,-48,60,-48);Line(3,51,-38,74,-38);
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<3;i++)
            {
                int x=side*(39+i*17),y=(i==1?-9:13)+side*8;
                Block(x-7,y,14,69-y);
                cut=true;
                for(int j=y+5;j<53;j+=8)Block(x-4,j,8,3);
                cut=false;
            }
            Block(-89,60,178,8);Line(4,-48,75,48,75);
        }

        void Clock()
        {
            for(int i=-2;i<=2;i++)Line(5,i*30,-82,i*30+18,-57,i*30+30,-82);
            Block(-90,-61,180,8);Block(-7,-57,14,28);
            foreach(int side in new[]{-1,1})
            {
                Block(side*72-5,-49,10,111);
                Line(5,side*72,-50,side*38,-50,side*72,-19);
            }
            Ring(0,8,57,7);
            Ring(0,8,49,2);
            for(int i=0;i<60;i++)
            {
                double a=i*6*Rad,x=Math.Sin(a),y=-Math.Cos(a);
                double r=i%5==0?36:43;
                Line(i%5==0?4.5:2,x*r,y*r+8,45*x,45*y+8);
            }
            Line(7,0,8,-23,-7);Line(5,-7,15,27,-16);
            Ring(0,8,6,4);
            Line(5,-65,76,65,76);
        }

        void Gate()
        {
            Disc(0,-48,28);
            cut=true;Block(-27,-56,49,3);Block(-28,-49,56,3);cut=false;
            Shape(-78,-45,-53,-39,0,-36,53,-39,78,-45,68,-29,44,-25,-44,-25,-68,-29);
            Block(-68,-14,136,9);
            foreach(int s in new[]{-1,1})
            {
                Shape(s*37,-27,s*49,-27,s*56,52,s*39,52);
                Block(s*48-13,41,26,11);
                Line(3,s*62,-6,s*62,7);
                Disc(s*62,14,9);Block(s*62-4,22,8,5);
                cut=true;Block(s*62-7,12,14,4);cut=false;
            }
            Block(-11,-29,22,25);
            cut=true;Block(-6,-24,12,14);cut=false;
            Line(4,-39,1,-22,8,0,11,22,8,39,1);
            for(int i=-1;i<=1;i++)Line(3,i*18,10,i*18-3,16,i*18+1,17,i*18-3,23);
            Line(5,-77,51,77,51);
            for(int i=0;i<3;i++)Block(-33-i*7,58+i*9,66+i*14,4);
        }

        void Pines()
        {
            Disc(37,-48,21);
            Shape(-92,18,-32,-43,-16,-66,-2,-63,23,-32,45,-14,90,8,90,24,-90,24);
            cut=true;
            Shape(-50,-11,-15,-60,-4,-57,33,-14,7,-32,9,-21,-11,-35,-22,-22,-20,-35);
            Line(3,-58,12,-29,-8);Line(3,-36,12,-22,1);Line(3,10,-11,39,13);
            cut=false;
            Line(3,-73,-37,-51,-37);Line(3,33,-27,74,-27);
            Block(-42,31,89,3);Block(-36,40,62,3);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<2;i++)
                {
                    int x=side*(44+i*22),y=(i==0?10:-9)+side*7;
                    Block(x-4,y,8,67-y);
                    for(int j=0;j<3;j++)
                    {
                        int w=11+j*4,b=y+j*15;
                        cut=true;Shape(x,b-9,x-w-4,b+20,x+w+4,b+20);cut=false;
                        Shape(x,b,x-w,b+21,x+w,b+21);
                    }
                }
            }
            Rails(47);Block(-70,46,140,5);
        }

        void WestPlaza()
        {
            // Department store facades above the opening in the west plaza.
            Shape(-82,-12,-82,-40,-9,-61,-9,-12);
            Shape(-5,-12,-5,-71,72,-48,72,-12);
            Line(4,-1,-71,-1,-79);
            cut=true;
            for(int i=0;i<5;i++)
            {
                Line(3,-75,-36+i*6,-15,-53+i*8);
                Line(3,2,-63+i*9,70,-43+i*6);
            }
            for(int i=0;i<6;i++)Line(2,8+i*11,-63+i*3,8+i*11,-14);
            cut=false;
            Line(4,-71,-55,-49,-55);Line(3,-61,-63,-32,-63);
            Line(5,-93,-12,93,-12);
            for(int i=-4;i<=4;i++)Block(i*20-3,-12,6,24);
            // Elliptical opening and the concrete ramp curling down to parking.
            // Three passes keep the two sides of the parapet continuous.
            Line(4,-92,9,92,9);
            Line(4,-91,33,91,33);Line(4,-76,42,76,42);
            for(int i=0;i<4;i++)
            {
                cut=i==0 || i==2;
                double width=i==0?18:i==1?13:i==2?9:2;
                for(int j=0;j<=320;j++)
                {
                    double t=j/320.0,a=(3-2.5*t)*Math.PI,r=10+t*65;
                    double x=Math.Cos(a)*r,y=26+Math.Sin(a)*r*.51;
                    Disc(x,y,width*(.62+.38*t));
                }
                Line(2*width,0,64,65,68);
            }
        }

        void WestTowers()
        {
            Disc(-51,-40,22);
            cut=true;Block(-76,-38,50,4);Block(-72,-30,46,3);cut=false;
            Line(3,-54,-70,-24,-70);Line(3,-76,-13,-54,-13);
            // Three distinct silhouettes from the first generation of office towers.
            Shape(-54,19,-54,-24,-38,-38,-25,-31,-25,19);
            Shape(-22,19,-22,-64,4,-76,16,-64,16,19);
            Shape(20,19,20,-49,39,-58,60,-50,60,19);
            Block(30,-61,13,7);Line(3,36,-61,36,-70);
            Block(65,-18,18,37);
            cut=true;
            for(int i=0;i<6;i++)Line(3,-51,-19+i*7,-38,-29+i*8,-29,-24+i*8);
            for(int i=0;i<5;i++)Line(2.6,-17+i*4.5,-60-i*2,-17+i*4.5,14);
            for(int i=0;i<8;i++)Line(2.8,7,-64+i*10,13,-59+i*9);
            for(int i=0;i<9;i++)Line(3,24,-44+i*7,39,-51+i*8,56,-45+i*7);
            for(int i=0;i<4;i++)Block(69,-13+i*7,10,3);
            // A three-quarter view of a short electric train in front of the towers.
            Shape(-90,-1,-74,-7,-32,-7,88,17,88,66,-90,78);
            cut=false;
            Shape(-78,46,-78,10,-72,1,-38,1,-31,9,-31,55,-70,55);
            Shape(-27,3,30,14,30,42,-27,51);
            Shape(34,15,88,24,88,33,34,42);
            cut=true;
            Block(-72,12,13,18);Block(-55,12,6,18);Block(-45,12,9,18);
            Block(-80,34,51,5);Disc(-68,46,3.5);Disc(-40,46,3.5);
            for(int i=0;i<5;i++)
            {
                double x=-22+i*10;
                Shape(x,13+i*1.5,x+6,14+i*1.5,x+6,29,x,29);
            }
            Line(3,-27,37,29,33);
            for(int i=0;i<5;i++)Block(38+i*9,22+i,5,8-i);
            cut=false;
            Line(5,-76,67,91,40);Line(4,-77,78,91,45);
            for(int i=0;i<7;i++)Line(3,-39+i*14,77-i*3,-43+i*14,61-i*2.3);
        }

        void Hijiri()
        {
            // Dome of Nikolai-do above the river, behind the open spandrels.
            Line(3,10,-78,10,-64);Line(3,5,-74,15,-74);
            Disc(10,-48,16);Block(-6,-48,32,14);Block(-10,-51,40,4);
            cut=true;
            Line(2.5,9,-62,5,-58,4,-54);Line(2.5,12,-62,16,-58,17,-54);
            for(int i=-1;i<=1;i++)Block(8+i*8,-44,4,8);
            cut=false;
            Shape(35,-34,35,-46,42,-57,49,-46,49,-34);
            cut=true;Block(40,-45,4,9);cut=false;
            Line(3,-60,-49,-28,-49);Line(3,-46,-57,-15,-57);
            Line(3,-39,-42,-17,-42);
            Line(3,-86,-32,86,-32);
            for(int i=-7;i<=7;i++)Block(i*10-1.5,-32,3,9);
            Block(-94,-25,188,7);
            for(int s=-1;s<=1;s+=2)
            {
                Block(s*76-6,-34,12,70);Block(s*76-9,33,18,8);
                for(int i=0;i<4;i++)
                {
                    double x=31+i*11;
                    Line(4,s*(x-5),-16,s*(x-5),-14+i*i*1.65);
                    Shape(s*(x-6),-20,s*(x+6),-20,s*(x+6),-9,s*x,-15,s*(x-6),-9);
                }
            }
            for(int i=0;i<=160;i++)
            {
                double a=i*Math.PI/160;
                Disc(70*Math.Cos(a),37-54*Math.Sin(a),4.6);
            }
            // Marunouchi cars and the parallel girders over the water.
            for(int i=-1;i<=1;i++)
            {
                int x=i*36;
                Block(x-16,7,32,18);
                cut=true;
                for(int j=-1;j<=1;j++)Block(x+j*10-3.5,10,7,7);
                Block(x-16,20,32,2.5);
                cut=false;
            }
            Line(5,-78,31,78,31);
            for(int s=-1;s<=1;s+=2)
            {
                Block(s*31-5,32,10,14);
                Line(3,s*20,33,s*28,40);Line(3,s*42,33,s*34,40);
                Line(4,s*11,47,s*57,47);
                Line(3,s*34,54,s*66,54);
                Line(3,s*15,61,s*45,61);
            }
            Line(4,-21,54,19,54);Line(4,-39,69,17,69);Line(3,-9,76,23,76);
        }

        void Matsuzumi()
        {
            // Upper and lower chords and the open triangular web over the road.
            Line(3,38,-59,72,-59);Line(3,47,-50,79,-50);
            for(int i=0;i<12;i++)
            {
                double t=i/12.0,u=(i+1)/12.0,v=(t+u)/2;
                double x=t*147-87,z=u*147-87;
                double a=17+t*17-315*t*(1-t),b=17+u*17-315*u*(1-u);
                double d=17+v*17-315*v*(1-v);
                Line(4,x,a,z,b);
                Line(3,x,a+14,z,b+14);
                Line(3,x,a+13,(x+z)/2,d,z,b+13);
                if(i>0)Line(3,x,a+14,x,19+21*t);
            }
            // Sōbu train approaching the east abutment.
            cut=true;
            Shape(-89,1,13,-21,63,-21,91,0,91,44,10,44,-89,24);
            cut=false;
            Shape(-90,5,-45,-3,-45,21,-90,17);
            Shape(-41,-4,11,-15,11,30,-41,22);
            Shape(15,31,15,-8,22,-16,59,-16,66,-8,66,31);
            cut=true;
            for(int i=0;i<5;i++)
            {
                Block(-85+i*8,8-i,5,6+i);
                double x=-37+i*9.5;
                Shape(x,2-i*1.6,x+6,1-i*1.6,x+6,14,x,14);
            }
            Block(20,-1,18,16);Block(42,-1,19,16);
            Block(32,-12,17,7);
            Disc(24,-8,3);Disc(57,-8,3);
            Disc(24,24,3);Disc(57,24,3);Block(34,21,13,6);
            cut=false;
            Line(3,46,11,53,3);Line(2,53,12,58,6);
            Block(21,31,10,8);Block(51,31,10,10);
            Line(8,-93,23,86,45);
            Line(3,-93,30,86,54);
            for(int i=-4;i<=3;i++)Line(4,i*21,34+i*2.5,i*21-10,41+i*3);
            Block(-60,35,14,35);Block(22,48,21,43);
            Line(4,-61,37,-32,41,-47,53);Line(5,3,47,24,64);
            Line(3,-32,61,-13,61);Line(3,-21,70,9,70);
        }

        void Shimbashi()
        {
            // Setting sun behind the preserved tank locomotive on the plaza.
            Disc(-10,-55,21);
            cut=true;Block(-36,-53,52,4);Block(-36,-45,52,3);cut=false;
            Line(3,-57,-60,-30,-60);Line(3,-65,-52,-43,-52);
            Line(3,22,-68,49,-68);Line(3,31,-60,63,-60);
            // Dome, chimney, smokebox, water tank and the cab overhang.
            Block(-69,-2,143,18);Block(-57,-23,118,25);
            Block(-53,-34,11,14);Block(-56,-37,17,6);
            Disc(-20,-25,9);Block(-29,-25,18,9);
            Disc(5,-25,6);Block(-1,-25,12,9);
            Block(20,-39,35,43);Block(16,-45,44,7);
            Block(55,-19,16,24);
            Line(4,-65,-17,-65,0);Ring(-65,-19,5,3);
            Line(3,-74,5,-74,21,-66,21,-66,9);
            cut=true;
            Block(26,-34,10,14);Block(40,-34,10,14);
            Line(3,-52,-16,-35,-16);Line(3,-47,-20,-47,-4);
            Line(3,-29,-16,14,-16,14,4,-29,4,-29,-16);
            for(int i=0;i<6;i++)Disc(-23+i*6,-9,1.4);
            Line(3,22,-10,52,-10);Block(60,-13,11,4);
            Block(-69,9,144,3);
            cut=false;
            // Three spoked drivers, leading truck and trailing bogie.
            foreach(int x in new[]{-58,46,65})Ring(x,33,8,4);
            for(int x=-32;x<=26;x+=29)
            {
                Ring(x,28,13,4);
                for(int i=0;i<4;i++)
                {
                    double a=i*Math.PI/4,dx=Math.Cos(a)*11,dy=Math.Sin(a)*11;
                    Line(2.6,x-dx,28-dy,x+dx,28+dy);
                }
                Disc(x,28,4);
            }
            Block(-66,14,21,10);Block(37,14,37,11);
            cut=true;Line(8,-54,21,-34,32,24,32);cut=false;
            Line(3.5,-54,21,-34,32,24,32);
            Block(-78,43,156,6);
            for(int i=-3;i<=3;i++)Block(i*20-6,49,12,7);
            Block(-74,56,148,5);
            Line(4,-39,70,39,70);Line(3,-21,78,21,78);
        }

        // Paired trains seen from the island, then two crossing stair runs.
        void Mitsuke()
        {
            for(int sign=-1;sign<=1;sign+=2)
            {
                int x=sign*39;
                Block(x-29,-37,58,68);Block(x-23,-43,46,76);
                Disc(x,34,9);
                cut=true;
                Block(x-23,-25,46,30);
                Block(x-32,13,64,5);
                Disc(x+16,24,4);Disc(x-16,24,4);
                cut=false;
                Block(x-3,-29,6,36);
                if(sign==1)Block(x+12,-28,4,37);
                Line(4,x-12,34,x-29,63);Line(4,x+12,34,x+23,51);
                Line(3,x-17,43,x+16,43);Line(3,x-21,51,x+20,51);
            }
            Block(-42,-58,84,7);
            Line(4,0,-69,0,-56);
        }

        void Yotsuya()
        {
            // A bridge over the green cutting and a train passing beneath it.
            Block(-94,-25,188,10);
            for(int x=-72;x<=72;x+=12)Block(x-2,-43,4,23);
            Line(4,-86,-43,86,-43);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Shape(85*sign,-19,83*sign,63,19*sign,77,58*sign,-19);
                for(int i=0;i<4;i++)Disc(sign*(66-i*7),6+i*12,12);
                Line(4,sign*7,36,sign*21,77);
            }
            Block(-29,-3,58,43);Block(-23,-10,46,56);
            cut=true;
            for(int i=-1;i<=1;i++)Block(i*17-6,1,13,19);
            Block(-32,25,64,4);Disc(18,34,4);Disc(-18,34,4);
            cut=false;
            Line(4,-40,53,40,53);Line(4,-42,62,42,62);
        }

        void Ginza()
        {
            // Ginza 4-chome. Lantern and clock above the curved stone corner.
            Shape(-19,-65,-14,-75,0,-81,14,-75,19,-65);
            Block(-24,-65,48,5);Block(-20,-61,40,44);
            Block(-24,-27,48,6);Block(-27,-18,54,7);
            cut=true;
            for(int i=-1;i<=1;i++)Block(i*7-1.5,-74,3,7);
            Disc(0,-44,14);cut=false;
            for(int i=0;i<12;i++)
            {
                double t=i*Math.PI/6;
                Disc(11.5*Math.Cos(t),-44+11.5*Math.Sin(t),1.25);
            }
            Line(3,-6,-48,0,-44,8,-49);Disc(0,-44,2.4);
            for(int side=-1;side<=1;side+=2)
            {
                Line(3,side*34,-45,side*73,-45);
                Line(3,side*47,-37,side*81,-37);
                Line(3,side*35,-52,side*52,-52);
                // Floor bands and window openings foreshorten towards the sides.
                Shape(0,-12,side*18,-11,side*88,5,side*88,44,side*18,53,0,54);
                Line(4,0,-12,side*18,-11,side*88,5);
                cut=true;
                for(int floor=0;floor<4;floor++)
                {
                    double y=-5+floor*11;
                    for(int bay=0;bay<6;bay++)
                    {
                        double x=7+bay*16-bay*bay*.6,h=(x<18?0:x-18)*.18;
                        double top=y+h*(1-floor*.22);
                        Block(side*x-5+bay*.42,top,10-bay*.84,7-bay*.5);
                    }
                }
                Line(3,0,38,side*18,38,side*82,36);
                cut=false;
                // The diagonal zebra stripes lead up to the shopfronts.
                for(int i=0;i<3;i++)
                {
                    int x=5+17*i;
                    Shape(side*x,59,side*(x+10),59,side*(x+28),92,side*(x+10),92);
                }
            }
            cut=true;
            for(int i=-3;i<=3;i++)Block(i*14-4,43,8,12);
            cut=false;
        }

        // A fresh plate keeps the ink independent of the order of display.
        StationDie(){}
        // An extra ink colour on a paired photograph. This plate has no
        // itinerary number and cannot appear in the travel journal.
        public static byte[] Companions()
        {
            var die=new StationDie();
            die.Bench();
            return die.Ink(49);
        }

        void Bench()
        {
            // Two heads and folded lapels seen through a coach window.
            Block(-88,-62,176,121);
            cut=true;
            Line(13,-75,-44,75,-44);
            Block(-81,-44,162,73);
            cut=false;
            Block(-3,-50,6,58);
            foreach(int s in new[]{-1,1})
            {
                double x=s*35;
                Disc(x,-16,16);
                Line(12,x-19,30,x-18,19,x-14,14,x-6,10,x+6,10,x+14,14,x+18,19,x+19,30);
                Block(x-16,15,32,21);
                cut=true;
                Shape(x-11,7,x+11,7,x,25);
                cut=false;
                Line(4,x-3,12,x+2,12,x,17);
            }
            cut=true;
            Line(5,-82,41,82,41);
            cut=false;
            Line(5,-50,68,50,68);
            foreach(int x in new[]{-23,23})Disc(x,68,10);
            Frame(false);
        }

        public static byte[] Impression(int index)=>new StationDie().Print(index);
        public static byte[] Seaside()=>new StationDie().Print(7,true);

        byte[] Print(int index,bool coast=false)
        {
            switch(index)
            {
                case 0:Train();break;
                case 1:Terminal();break;
                case 2:Bridge();break;
                case 3:Ginkgo();break;
                case 4:Tower();break;
                case 5:Clock();break;
                case 6:Gate();break;
                case 7:Pines();break;
                case 8:WestPlaza();break;
                case 9:WestTowers();break;
                case 10:Hijiri();break;
                case 11:Matsuzumi();break;
                case 12:Shimbashi();break;
                case 13:Ginza();break;
                case 14:Mitsuke();break;
                case 15:Yotsuya();break;
                default:throw new ArgumentOutOfRangeException(nameof(index));
            }
            Frame(coast);
            return Ink((uint)(index+31));
        }

        byte[] Ink(uint grain)
        {
            // Fixed pressure variation and tiny dry flecks, stable across redraws.
            for(int i=0;i<plate.Length;i++)
            {
                if(plate[i]==0)continue;
                grain=unchecked(grain*1664525u+1013904223u);
                plate[i]=(byte)((grain>>24)<10?75:221+(grain>>27));
            }
            return plate;
        }
    }
}
