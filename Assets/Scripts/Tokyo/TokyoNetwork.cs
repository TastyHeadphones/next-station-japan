using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shiosai
{
    // Geographic positions are local metres east and north of Marunouchi. Distances
    // follow the alignment, not the straight line between the two station centroids.
    public sealed class TokyoStop
    {
        public readonly string Name, Roman;
        public readonly Vector2 Location;
        public readonly bool Daylight, SidePlatforms;
        public readonly int PreviousMetres;
        public TokyoStop(string[] fields)
        {
            Name=fields[0]; Roman=fields[1];
            Location=new Vector2(int.Parse(fields[2]),int.Parse(fields[3]));
            Daylight=fields[4][0]=='D'; SidePlatforms=fields[4][1]=='S';
            PreviousMetres=int.Parse(fields[5]);
        }
    }

    public sealed class TokyoLine
    {
        internal TokyoNetwork Network;
        RailClock timetable;
        public RailClock Timetable => timetable??=new RailClock(this);
        public readonly string Code, Name, Roman;
        public readonly int Colour;
        public int Diagram {get;internal set;}
        public readonly List<TokyoStop> Stops=new();
        public bool National => Code[0]=='J';
        public bool Circular => Code=="JY";
        public int Count => Stops.Count-(Circular?1:0);
        public bool Small => Code=="M"||Code=="Mb"||Code=="G";
        public int Cars => Code switch {
            "Mb" or "Cb" => 3, "G" or "M" or "S" or "I" or "JA" or "JM" => 6,
            "A" or "H" or "Y" or "Z" or "T" => 8, "JI" or "JX" => 4, "JE" or "JN" or "JH" => 6,
            _ => 10
        };
        public float CarLength => Code=="G"?16:Small||Code=="A"||Code=="H"?18:20;
        public float PlatformLength => Mathf.Max(64,Cars*CarLength+8);
        public float HalfLength => PlatformLength*.5f;
        public float Width => Code=="M"?9.2f:Code=="S"?10.4f:National?9.6f:8.8f;
        public int Doors => Code=="JX"?2:CarLength<19 || Code is "JO" or "JT" or "JU" or "JTk"?3:4;
        public string Operator => National?"東都鉄道":Code=="A"||Code=="I"||Code=="S"?"京央市電":"帝京地下鉄";
        public TokyoLine(string[] fields)
        {
            Code=fields[0].Substring(1); Name=fields[1]; Roman=fields[2]; Colour=Convert.ToInt32(fields[3],16);
        }
        public int Index(string station)
        {
            for(int i=0;i<Stops.Count;i++)if(Stops[i].Name==station)return i;
            return -1;
        }
        public int Connection(string name)
        {
            int exact=Index(name);
            if(exact>=0)return exact;
            string key=TokyoNetwork.Interchange(name);
            return Stops.FindIndex(s=>TokyoNetwork.Interchange(s.Name)==key);
        }
        public int Neighbour(int station,int direction)
        {
            int next=station+direction;
            return Circular?(next+Count)%Count:next>=0&&next<Count?next:-1;
        }
        public float Metres(int from,int to) =>
            Circular && Mathf.Abs(from-to)>1?Stops[Count].PreviousMetres:Stops[Math.Max(from,to)].PreviousMetres;
        public float Centre(int car) => (car-(Cars-1)*.5f)*CarLength;
        public int Car(float z) => Mathf.Clamp(Mathf.FloorToInt(z/CarLength+Cars*.5f),0,Cars-1);
        public float Door(int j) => (j-(Doors-1)*.5f)*(CarLength-6)/(Doors-1);
        public float DoorNear(float z)
        {
            float centre=Centre(Car(z)),nearest=1000;
            for(int i=0;i<Doors;i++)
            {
                float p=centre+Door(i);
                if(Mathf.Abs(z-p)<Mathf.Abs(z-nearest))nearest=p;
            }
            return nearest;
        }
        public string Direction(int index,int dir)
        {
            if(!Circular) return Stops[dir>0?Count-1:0].Name;
            return dir>0?"内回り":"外回り";
        }
    }

    public sealed class TokyoNetwork
    {
        public readonly List<TokyoLine> Lines=new();
        public readonly Dictionary<string,List<TokyoLine>> Transfers=new();
        public TokyoLine Line(string id)
        {
            foreach(var line in Lines)if(line.Code==id)return line;
            return null;
        }

        // Preserve the lettering on each system, including distinct station names
        // for the same interchange. These links can include a walk outside the gates.
        public static string Interchange(string name) => name switch
        {
            "市ヶ谷"=>"市ケ谷","江戸橋"=>"日本橋","新御茶ノ水" or "小川町"=>"淡路町",
            "馬喰横山" or "東日本橋"=>"馬喰町","永田町"=>"赤坂見附",
            "仲御徒町"=>"御徒町","上野広小路"=>"御徒町","有楽町"=>"日比谷",
            "明治神宮前"=>"原宿","春日"=>"後楽園",_=>name
        };

#if NSJ_OTEMACHI_DEMO
        public static bool Demo=>true;
#else
        public static bool Demo=>false;
#endif

        public TokyoNetwork():this(Demo || SampleTrip.Active){}
        public TokyoNetwork(bool otemachiOnly)
        {
            var rows=Resources.Load<TextAsset>("Tokyo1980").text.Split('\n');
            TokyoLine line=null;
            var interchange=new Dictionary<string,List<TokyoLine>>();
            // The demo skips lines but uses the same printed cards as the full fleet.
            int card=0;
            foreach(var row in rows)
            {
                if(string.IsNullOrWhiteSpace(row))continue;
                var fields=row.Trim().Split('|');
                if(fields[0][0]=='@')
                {
                    line=new TokyoLine(fields){Network=this,Diagram=card++};
                    if(otemachiOnly && line.Code is not ("M" or "T" or "C" or "I"))line=null;
                    else Lines.Add(line);
                    continue;
                }
                if(line==null)continue;
                var stop=new TokyoStop(fields);
                line.Stops.Add(stop);
                string key=Interchange(stop.Name);
                if(!interchange.TryGetValue(key,out var list)) interchange.Add(key,list=new List<TokyoLine>());
                Transfers[stop.Name]=list;
                if(!list.Contains(line))list.Add(line);
            }
        }
    }
}
