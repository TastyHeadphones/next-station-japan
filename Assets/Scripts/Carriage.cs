using TMPro;
using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed class Carriage
    {
        public readonly Transform Body;
        readonly Transform[,] doors = new Transform[3,2];
        readonly TextMeshPro[] destinations = new TextMeshPro[2], panels = new TextMeshPro[2];
        readonly Geometry g = new(), glass = new();
        const int Livery = 0x008b8e, Shell = 0xf4f0df, Rubber = 0x162532, Blue = 0x104b58;
        int lastLeg = -1, lastStop = -2, language = -1;

        public Carriage(Transform parent)
        {
            Body = Root("Nagi Railway • Tide 728",parent);
            g.Box(0,-.143f,0,2.96f,.28f,19.72f,Dark,Metal);
            g.Box(0,.002f,0,2.84f,.024f,19.15f,0x969896,Cabin);
            g.Box(0,2.51f,0,2.66f,.25f,19.66f,Shell,Cabin);
            g.Box(0,2.685f,0,2.27f,.115f,19.45f,Chrome,Metal);
            for(int s=-1;s<=1;s+=2)
            {
                Side(s);
                Cab(s);
                for(int i=0;i<3;i++) DoorPair(i,s);
            }
            for(int i=-1;i<=1;i+=2)
            {
                float z = i*6.75f;
                g.Box(0,-.58f,z,2.38f,.49f,3.18f,Ink,Metal);
                for(int s=-1;s<=1;s+=2)
                {
                    float ax = z + s*1.03f;
                    g.Rod(new(-.82f,-.72f,ax),new(.82f,-.72f,ax),.12f,Ink);
                    foreach(float x in new[]{-.6f,.6f})
                        g.Rod(new(x-.09f,-.72f,ax),new(x+.09f,-.72f,ax),.397f,Dark,Metal,20);
                    g.Box(s*1.23f,-.595f,z,.19f,.3f,3.15f,0x48545b,Metal);
                    for(int j=-1;j<=1;j+=2)
                        g.Rod(new(s*1.22f,-.682f,z+j),new(s*1.37f,-.682f,z+j),.205f,0x58666a,Metal);
                }
                g.Box(0,2.835f,i*4.7f,1.96f,.26f,3.5f,Chrome,Metal);
                for(int j=0;j<13;j++) g.Box(0,2.97f,i*4.7f+j*.19f-1.17f,1.7f,.02f,.08f,Dark);
            }
            for(int i=0;i<6;i++) g.Box(0,-.52f,i*1.5f-3.75f,2.4f,.49f,1.35f,0x36434a,Metal);
            for(int i=-1;i<=1;i+=2)
            {
                g.Rod(new(i*.51f,2.8f,-1.2f),new(i*.51f,3.56f,0),.044f,Ink);
                g.Rod(new(i*.51f,3.56f,0),new(i*.51f,4.26f,-1),.037f,Ink);
            }
            g.Box(0,4.28f,-1,1.94f,.065f,.13f,Ink);
            for(int i=0;i<24;i++) Cushion(i);
            g.Bake("Enamel • frame • interior",Body);
            glass.Bake("Safety glass",Body,default,true);
        }

        void Side(int s)
        {
            g.Box(s*1.359f,2.42f,0,.36f,.105f,19.42f,Shell,Metal,roll:-s*39);
            g.Box(s*1.44f,2.255f,0,.106f,.26f,19.4f,Shell,Cabin);
            g.Box(s*1.512f,2.23f,0,.036f,.109f,19.32f,Livery,Metal);
            g.Box(s*1.512f,2.136f,0,.034f,.035f,19.34f,Coral,Metal);
            g.Box(s*.88f,2.35f,0,.235f,.038f,17.4f,White,Lamp);
            g.Box(s*.24f,2.35f,0,.054f,.066f,17.3f,Chrome,Metal);
            for(int i=0;i<36;i++) g.Box(s*.449f,2.365f,i*.47f-8.2f,.282f,.015f,.034f,Dark);
            for(int i=-1;i<=1;i+=2)
            {
                float z = i*3.2f;
                Skin(s,z,4.82f);
                g.Box(s*1.42f,1.45f,z,.131f,1.02f,.095f,Rubber);
                g.Box(s*1.43f,1.43f,z,.13f,.044f,4.47f,Chrome,Metal);
                glass.Box(s*1.43f,1.428f,z,.023f,1.005f,4.53f,Glass);
                g.Box(s*1.096f,.203f,z,.59f,.33f,4.31f,Chrome,Cabin);
                g.Box(s*.83f,.096f,z,.063f,.19f,4.25f,Ink);
                g.Box(s*.89f,1.98f,z,.48f,.036f,4.5f,Chrome,Metal);
                g.Rod(new(s*.62f,1.966f,z-2.2f),new(s*.62f,1.966f,z+2.2f),.025f,Chrome,Metal);
                for(int j=-1;j<=1;j++)
                {
                    float end = z+j*2.16f;
                    g.Rod(new(s*.68f,.26f,end),new(s*.68f,2.375f,end),.023f,Chrome,Metal);
                    if (j==0) continue;
                    g.Box(s*1.02f,.615f,end,.628f,.83f,.063f,Shell,Cabin);
                    g.Box(s*.693f,.62f,end,.055f,.84f,.054f,Livery);
                }
                for(int j=-4;j<=4;j++)
                {
                    float a = z+j*.457f;
                    int c = j == -4 || j == 4 ? Yellow : White;
                    g.Box(s*.615f,1.855f,a,.023f,.223f,.043f,c,Cabin);
                    g.Rod(new(s*.616f,1.77f,a),new(s*.616f,1.656f,a-.067f),.012f,c,Cabin);
                    g.Rod(new(s*.616f,1.77f,a),new(s*.616f,1.656f,a+.067f),.012f,c,Cabin);
                    g.Box(s*.616f,1.655f,a,.028f,.03f,.15f,c,Cabin);
                }
                // Four original tourism posters and overhead line diagrams.
                g.Box(s*1.33f,2.148f,z,.07f,.358f,4.4f,Shell,Cabin);
                for(int j=-1;j<=1;j+=2)
                {
                    float a = z+j*1.26f;
                    g.Box(s*1.28f,2.15f,a,.026f,.334f,.92f,j==1?0x4d91a1:0xcc6142,Cabin);
                    Label(Body,j==1?"海辺の旅  •  茜浜":"夕凪温泉",s*1.25f,2.15f,a,.109f,White,s*90);
                }
                g.Box(s*1.28f,2.15f,z,.035f,.041f,1.24f,Livery);
                for(int j=-1;j<=1;j++) g.Box(s*1.248f,2.15f,z+j*.49f,.045f,.096f,.096f,Coral);
                float cab = i*8.44f;
                Skin(s,cab,2.5f);
                g.Box(s*1.43f,1.433f,cab,.125f,1.02f,2.34f,Blue,Window);
                g.Box(s*1.505f,1.433f,cab,.037f,1.02f,.083f,Chrome,Metal);
                g.Box(s*1.496f,.18f,cab,.023f,.19f,.94f,Shell);
                Label(Body,"NAGI    728",s*1.515f,.185f,cab,.128f,Blue,-90*s);
            }
            Label(Body,"潮 彩 線     SHIOSAI LINE",s*1.533f,.688f,3.2f,.137f,White,-90*s);
        }

        void Skin(int s,float z,float width)
        {
            g.Box(s*1.434f,.454f,z,.122f,1.018f,width,Shell,Cabin);
            g.Box(s*1.43f,2.013f,z,.126f,.212f,width,Shell,Cabin);
            g.Box(s*1.503f,.682f,z,.038f,.326f,width,Livery,Metal);
            g.Box(s*1.503f,.445f,z,.039f,.08f,width,Coral,Metal);
            g.Box(s*1.445f,0,z,.145f,.128f,width,Chrome,Metal);
            g.Box(s*1.433f,.96f,z,.17f,.068f,width,Rubber);
            g.Box(s*1.433f,1.921f,z,.17f,.066f,width,Rubber);
            for(int j=-1;j<=1;j+=2)
            {
                g.Box(s*1.443f,1.42f,z+j*(width*.5f-.085f),.146f,1.015f,.172f,Shell,Cabin);
                g.Box(s*1.441f,1.43f,z+j*(width*.5f-.17f),.155f,1,.038f,Rubber);
            }
        }

        void DoorPair(int index,int s)
        {
            float z = Line.Doors[index];
            g.Box(s*1.386f,.007f,z,.255f,.039f,1.59f,Yellow);
            g.Box(s*1.279f,2.226f,z,.22f,.288f,1.7f,Shell,Cabin);
            g.Box(s*1.162f,2.216f,z,.026f,.213f,1.493f,Ink);
            Label(Body,"S 01    ─    S 02    ─    S 03",s*1.14f,2.214f,z,.113f,0x7effcd,90*s);
            for(int j=-1;j<=1;j+=2)
            {
                var part = new Geometry();
                part.Box(0,.458f,0,.074f,.896f,.79f,Chrome,Metal);
                part.Box(0,1.961f,0,.074f,.311f,.79f,Chrome,Metal);
                part.Box(s*.044f,.675f,0,.025f,.33f,.77f,Livery,Metal);
                part.Box(s*.044f,.446f,0,.025f,.078f,.77f,Coral);
                for(int k=-1;k<=1;k+=2)
                {
                    part.Box(0,1.349f,.34f*k,.079f,.947f,.118f,Chrome,Metal);
                    part.Box(0,1.353f,.28f*k,.081f,.945f,.038f,Rubber);
                    part.Box(0,1.353f+k*.458f,0,.081f,.043f,.57f,Rubber);
                }
                part.Box(0,1.06f,-j*.385f,.081f,2.1f,.028f,Rubber);
                part.Box(-s*.045f,.429f,-j*.33f,.014f,.81f,.047f,Yellow);
                float x = s<0 ? -1.312f : 1.427f;
                var tr = part.Bake("Sliding leaf",Body,new(x,0,z+j*.39f));
                part.Box(0,1.351f,0,.014f,.895f,.541f,Glass);
                part.Bake("Door window",tr,default,true);
                if (s<0) doors[index,(j+1)/2] = tr;
            }
        }

        void Cab(int s)
        {
            int idx = (s+1)/2;
            float yRot = s < 0 ? 0 : 180;
            g.Box(0,1.13f,s*9.2f,2.83f,2.52f,1.024f,Blue);
            g.Box(0,2.515f,s*9.716f,2.542f,.216f,.286f,Shell,Metal,pitch:s*19);
            g.Box(0,-.129f,s*9.968f,2.462f,.03f,.044f,Chrome,Metal);
            for(int h=0;h<7;h++)
                g.Box(0,-.196f-h*.044f,s*9.956f,2.38f,.021f,.011f,Dark);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(k*1.227f,2.134f,s*9.886f,.14f,.059f,.043f,0xffd693,Lamp);
                g.Box(k*1.211f,-.252f,s*9.976f,.153f,.246f,.052f,Chrome,Metal);
                g.Box(k*.633f,1.902f,s*9.922f,1.172f,.041f,.014f,Blue,Metal);
            }
            g.Box(0,1.2f,s*8.677f,2.78f,2.36f,.067f,Shell,Cabin);
            g.Box(0,1,s*8.63f,.833f,2.042f,.078f,Chrome,Metal);
            g.Box(0,1.39f,s*8.58f,.632f,.919f,.046f,Blue,Window);
            g.Box(0,2.185f,s*8.61f,1.973f,.26f,.113f,Ink);
            panels[idx]=Label(Body,"",0,2.19f,s*8.54f,.154f,0x91ffd7,90*(1-s));
            // Layered end cap, sloping glass surround and separate anti-climber.
            g.Box(0,.45f,s*9.768f,2.762f,1.103f,.234f,Livery,Metal);
            g.Box(0,.34f,s*9.903f,2.717f,.12f,.053f,Coral,Metal);
            g.Box(0,.162f,s*9.89f,2.658f,.178f,.067f,Shell,Metal);
            g.Box(0,1.619f,s*9.782f,2.694f,1.55f,.172f,Rubber);
            g.Box(0,2.396f,s*9.77f,2.56f,.138f,.254f,Livery,Metal);
            g.Box(0,2.137f,s*9.882f,2.067f,.32f,.051f,0x0b1a26);
            destinations[idx]=Label(Body,"",0,2.14f,s*9.924f,.226f,0xffc988,yRot);
            g.Box(0,.885f,s*9.921f,2.685f,.072f,.098f,Shell);
            g.Box(0,-.298f,s*9.644f,2.69f,.45f,.61f,0x64747b,Metal);
            g.Box(0,-.54f,s*9.685f,2.59f,.098f,.55f,Dark,Metal);
            g.Box(0,-.293f,s*9.959f,.794f,.368f,.1f,Ink);
            g.Box(0,-.286f,s*10.12f,.389f,.21f,.337f,0x414750,Metal);
            Label(Body,"N A G I",0,.59f,s*9.926f,.189f,White,yRot);
            Label(Body,"728",s*1.062f,.172f,s*9.94f,.113f,Blue,yRot);
            for(int k=-1;k<=1;k+=2)
            {
                g.Box(k*.638f,1.441f,s*9.89f,1.19f,.969f,.042f,0x244656,Window);
                g.Box(k*1.36f,1.627f,s*9.731f,.194f,1.476f,.24f,Blue,Metal,yaw:s*k*42);
                g.Box(k*1.37f,.383f,s*9.751f,.187f,.927f,.243f,Livery,Metal,yaw:s*k*37);
                g.Box(k*.994f,.62f,s*9.914f,.608f,.316f,.08f,Ink);
                for(int l=-1;l<=1;l+=2)
                {
                    float x=k*.99f+l*.139f;
                    g.Rod(new(x,.63f,s*9.948f),new(x,.63f,s*9.995f),.107f,Chrome,Metal,16);
                    g.Rod(new(x,.63f,s*9.96f),new(x,.63f,s*10.013f),.084f,l==k?0xff7259:0xfff7d3,Lamp,16);
                }
                g.Rod(new(k*.69f,.958f,s*9.926f),new(k*.23f,1.41f,s*9.93f),.018f,Ink);
                g.Box(k*.29f,1.411f,s*9.946f,.44f,.031f,.041f,Rubber,roll:-k*15);
            }
        }

        void Cushion(int id)
        {
            Vector3 p=Line.Seat(id);
            float s=Mathf.Sign(p.x);
            int c=id<4?0x8e5663:id%4<2?0x17747b:0x207b80;
            g.Box(p.x,.413f,p.z,.561f,.145f,.675f,c,Fabric,roll:s*-4);
            g.Box(s*1.274f,.687f,p.z,.143f,.508f,.673f,c,Fabric,roll:s*-8);
            g.Box(s*.758f,.408f,p.z,.044f,.081f,.675f,c,Fabric);
            for(int i=-2;i<=2;i++)
                g.Box(s*1.195f,.798f,p.z+i*.122f,.013f,.095f,.04f,0x8eb8a9,Fabric,roll:-s*8);
        }

        public void Update(Line.State state, Words words)
        {
            Body.localPosition = new(0,0,state.Z);
            for(int i=0;i<3;i++)
            for(int j=0;j<2;j++)
                doors[i,j].localPosition = new(-1.312f,0,Line.Doors[i]+(2*j-1)*(.39f+.764f*state.Door));
            if (state.Index==lastLeg && lastStop==state.Station && language==words.Current) return;
            lastLeg=state.Index; lastStop=state.Station; language=words.Current;
            int end=state.Trip.To>state.Trip.From?2:0;
            foreach(var sign in destinations)
                sign.text = (new[]{"普通","快速","急行"})[(int)state.Trip.Kind]+"   "+Line.Kanji[end];
            foreach(var sign in panels)
                sign.text = state.Stopped ? words.Station(state.Station) : "→  "+words.Station(state.Trip.To);
        }
    }
}
