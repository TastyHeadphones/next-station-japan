using UnityEngine;

namespace Shiosai
{
    // Four leaves printed from the same atlas as the signs above the doors.
    // Diagram numbers are stable across the demo and full network.
    public static class PocketGuide
    {
        public static Vector4 Cards(TokyoLine line)
        {
            var result=new Vector4(line.Diagram,-1,-1,-1);
            int count=1;
            void Add(TokyoLine other)
            {
                for(int i=0;i<count;i++)if(other.Diagram==result[i])return;
                if(count<4)result[count++]=other.Diagram;
            }
            var network=line.Network;
            foreach(string name in Hubs)
                if(line.Index(name)>=0)
                    foreach(var transfer in network.Transfers[name])Add(transfer);
            for(int i=0;count<4 && i<line.Count;i++)
                foreach(var transfer in network.Transfers[line.Stops[i].Name])Add(transfer);
            for(int i=0;count<4 && i<network.Lines.Count;i++)Add(network.Lines[i]);
            return result;
        }
        static readonly string[] Hubs={"大手町","御茶ノ水","東京","新宿"};

        // The upper and lower margins rise a little where the paper curls.
        // Two faces per strip keep the type readable from either side.
        internal static Mesh Fold()
        {
            var g=new ShowaMesh(Geometry.Tailor.Cloth);
            const int cuts=24;
            for(int side=0;side<=1;side++)
            for(int i=0;i<=cuts;i++)
            {
                float u=(float)i/cuts,t=u*2-1;
                float z=32*(1-Mathf.Abs(t))-7*Mathf.Sin(2*Mathf.PI*Mathf.Abs(t));
                for(int j=0;j<3;j++)
                {
                    float y=(j-1)*116+(1-t*t)*3;
                    int n=g.PassengerPoint(new(t*205,y,z+(side==0?-1:1)+3*(j-1)*(j-1)),0xffffff,44);
                    g.PassengerUV(n,new(side==0?u:1-u,.5f*j));
                    if(j==0 || i==0)continue;
                    if(side==0)
                    {
                        g.PassengerTriangle(n-4,n-3,n);
                        g.PassengerTriangle(n-4,n,n-1);
                    }
                    else
                    {
                        g.PassengerTriangle(n-4,n,n-3);
                        g.PassengerTriangle(n-4,n-1,n);
                    }
                }
            }
            g.PassengerFinish(0);
            return g.FinishMesh("折りたたみ路線図");
        }
    }
}
