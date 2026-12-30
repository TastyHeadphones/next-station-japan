using UnityEngine;
using static Shiosai.ShowaMesh;
using static Shiosai.OtemachiPlan;

namespace Shiosai
{
    internal sealed partial class OtemachiStructure
    {
        // The 30 January 1975 ministry circular 鉄総第49号 calls for fire
        // doors between lines, alarms and indoor hydrants. The fittings,
        // colours and sites here are estimates, not a survey of the retrofit.
        // Bake into each hall in its own floor coordinates, like the wall cases.
        static void PassageFittings(Geometry mesh,int level)
        {
            if(level==2)
            {
                // Tōzai promenade. Leave the entire lowered crossing clear.
                Cabinet(230,4.1f,0);
                Door(240,-4.1f,180);
                Cabinet(284,-4.1f,180);
                Door(303,4.1f,0);
                return;
            }
            // Steel guides at the edges of the opening. The shutter is up.
            // Fit each hood in the gap between the fluorescent fittings.
            Shutter(197,183,90,5);
            Shutter(172,88,0,5.6f);
            Shutter(146,0,90,8.2f);
            Shutter(18,0,90,8.2f);
            Shutter(-14,-67,90,5.6f);

            // Hand-placed in gaps in the wall displays. The long former
            // bank link has a pair of service doors in different runs.
            Cabinet(196,185.5f,0);
            Cabinet(52,185.5f,0);
            Cabinet(118,180.5f,180);
            Door(104,185.5f,0);
            Door(186,180.5f,180);
            Cabinet(174.8f,176,90);
            Door(169.2f,159,-90);
            Cabinet(169.2f,119,-90);
            Cabinet(169.2f,89.8f,-90);
            Door(174.8f,86.1f,90);
            Cabinet(174.8f,34,90);

            // East-west promenade, Chiyoda and the public link to Mita.
            Cabinet(153,4.1f,0);
            Door(151,-4.1f,180);
            Cabinet(95,-4.1f,180);
            Door(80,4.1f,0);
            Cabinet(28,4.1f,0);
            Cabinet(2.8f,-30,90);
            Door(-2.8f,-31,-90);
            Cabinet(-6,-69.8f,180);
            Door(-16,-64.2f,0);
            Cabinet(-25.2f,-111,90);
            Door(-30.8f,-151,-90);
            Cabinet(-25.2f,-172,90);

            void Shutter(float x,float z,int yaw,float width)
            {
                var centre=new Vector3(x,0,z);
                var rotation=Quaternion.Euler(0,yaw,0);
                void Part(float u,float y,float d,float w,float h,float depth,int colour,int type)
                {
                    var p=centre+rotation*new Vector3(u,y,d);
                    mesh.Box(p.x,y,p.z,w,h,depth,colour,type,yaw:yaw);
                }
                // Folded metal pelmet, underside slot and lower closing bar.
                Part(0,Ceiling-.127f,0,width-.16f,.258f,.386f,0xa59e8c,Enamel);
                Part(0,2.86f,0,width-.17f,.044f,.198f,0x373731,Steel);
                Part(0,2.82f,0,width-.12f,.083f,.067f,0x858781,Steel);
                Part(0,2.772f,0,width-.12f,.022f,.077f,0x4a4641,Grip);
                for(int s=-1;s<=1;s+=2)
                {
                    Part(0,2.902f,s*.192f,width-.19f,.022f,.019f,Nickel,Bright);
                    // One open U-channel per wall with a steel foot guard.
                    float u=s*(width*.5f-.046f);
                    Part(u,1.525f,0,.081f,3.05f,.175f,0x645e51,Steel);
                    Part(u-s*.041f,1.547f,0,.014f,2.54f,.086f,0x393833,Grip);
                    for(int j=-1;j<=1;j+=2)
                        Part(u-s*.039f,1.51f,j*.063f,.052f,2.98f,.043f,Nickel,Bright);
                    Part(u-s*.025f,.149f,0,.109f,.298f,.196f,0x777671,Steel);
                    Part(u-s*.025f,.311f,0,.11f,.023f,.198f,Aluminium,Bright);
                    // Fixings and the cover joints are visible from either side.
                    for(int j=-1;j<=1;j+=2)
                    {
                        Part(j*width*.305f,3,s*.194f,.012f,.223f,.008f,0x554f44,Steel);
                        Part(j*(width*.5f-.273f),3,s*.198f,.204f,.134f,.012f,0x716d60,Steel);
                        for(int k=-1;k<=1;k++)
                            Part(j*(width*.5f-.273f),3+k*.033f,s*.207f,.155f,.014f,.011f,Nickel,Bright);
                    }
                }
            }

            void Door(float x,float z,int yaw)
            {
                var wall=new PassageWall(mesh,x,z,yaw);
                // Recessed plant-room doors with a fixed ventilation grille,
                // kick plate, lever, jamb stops and barrel hinges.
                wall.Part(0,1.065f,.02f,1.166f,2.13f,.054f,0x4e5046,Steel);
                wall.Part(0,1.063f,.047f,1.134f,2.107f,.024f,0x999782,Enamel);
                wall.Part(0,1.043f,.06f,1.018f,2.076f,.013f,0x363932,Steel);
                wall.Part(0,1.041f,.068f,.988f,2.036f,.013f,0x858776,Enamel);
                wall.Part(0,.119f,.078f,.962f,.172f,.013f,0x999884,Steel);
                wall.Part(0,.535f,.082f,.751f,.456f,.025f,Nickel,Bright);
                wall.Part(0,.535f,.093f,.71f,.419f,.013f,0x34342e,Steel);
                for(int j=-5;j<=5;j++)
                    wall.Part(0,.536f+.036f*j,.103f,.696f,.022f,.026f,0x80806f,Steel,22);
                for(int j=-1;j<=1;j++)
                    wall.Part(.499f,1.056f+j*.811f,.083f,.035f,.139f,.036f,Nickel,Bright);
                wall.Part(-.416f,1.017f,.08f,.062f,.196f,.023f,0xa99770,Bright);
                wall.Disc(-.416f,1.058f,.091f,.117f,.029f,Nickel,Bright);
                wall.Part(-.352f,1.058f,.116f,.161f,.024f,.023f,0xc9b588,Bright);
                wall.Part(-.416f,.973f,.094f,.008f,.022f,.008f,Black,Steel);
            }

            void Cabinet(float x,float z,int yaw)
            {
                var wall=new PassageWall(mesh,x,z,yaw);
                const int red=0xb22c1e;
                wall.Part(0,.882f,.021f,1.32f,1.308f,.057f,0x524d42,Steel);
                wall.Part(0,.882f,.05f,1.292f,1.282f,.015f,0xada896,Steel);
                wall.Part(0,.882f,.06f,1.224f,1.213f,.011f,0x473f36,Steel);
                wall.Part(-.152f,.882f,.07f,.896f,1.184f,.018f,0xddd5bd,Enamel);
                wall.Part(.455f,.882f,.07f,.283f,1.184f,.018f,0xc9c1aa,Enamel);
                for(int s=-1;s<=1;s+=2)
                    wall.Part(-.596f,.882f+s*.396f,.081f,.032f,.111f,.026f,Nickel,Bright);
                wall.Part(.21f,.918f,.083f,.088f,.138f,.016f,0x464237,Steel);
                wall.Part(.21f,.919f,.094f,.054f,.109f,.017f,Nickel,Bright);
                wall.Part(.21f,.964f,.108f,.062f,.016f,.026f,Aluminium,Bright);
                // Bell grille, red locator lens and alarm button. No game
                // interaction or light source. Raised lettering uses the mesh.
                for(int j=-3;j<=3;j++)
                    wall.Part(.455f,1.046f+j*.022f,.082f,.167f-.018f*Mathf.Abs(j),.011f,.011f,0x454033,Steel);
                wall.Disc(.455f,1.317f,.078f,.1f,.102f,0x797569,Steel);
                wall.Disc(.455f,1.317f,.098f,.128f,.082f,0xe22a19,Enamel,.066f);
                wall.Disc(.455f,.76f,.078f,.095f,.109f,red,Enamel);
                wall.Disc(.455f,.76f,.092f,.101f,.067f,0xe2c9a2,Enamel);
                wall.Disc(.455f,.76f,.099f,.113f,.042f,red,Enamel);
                wall.Part(.455f,.46f,.081f,.174f,.072f,.01f,0x696459,Steel);
                wall.Part(.455f,.46f,.088f,.148f,.046f,.007f,0xcabd96,Enamel);
                wall.HydrantMark(red);
            }
        }

        readonly struct PassageWall
        {
            readonly Geometry mesh;
            readonly Vector3 origin;
            readonly Quaternion rotation;
            readonly int yaw;
            public PassageWall(Geometry g,float x,float z,int angle)
            {
                mesh=g;origin=new(x,0,z);rotation=Quaternion.Euler(0,angle,0);yaw=angle;
            }
            Vector3 At(float x,float y,float depth)=>origin+rotation*new Vector3(x,y,-depth);
            public void Part(float x,float y,float d,float w,float h,float depth,int colour,int type,int pitch=0)
            {
                var p=At(x,y,d);
                mesh.Box(p.x,y,p.z,w,h,depth,colour,type,pitch:pitch,yaw:yaw);
            }
            public void Disc(float x,float y,float a,float b,float radius,int colour,int type,float end=-1)
                =>mesh.Rod(At(x,y,a),At(x,y,b),radius,colour,type,12,end);

            // 消火栓 in three small hand-drawn enamel stencils. Use flat strokes
            // in the hall mesh to avoid extra text objects or font atlases.
            public void HydrantMark(int colour)
            {
                var wall=this;
                float originX=-.493f;
                void Line(int x0,int y0,int x1,int y1)
                {
                    var a=wall.At(originX+.01f*x0,1.235f-.01f*y0,.083f);
                    var b=wall.At(originX+.01f*x1,1.235f-.01f*y1,.083f);
                    var edge=Vector3.Cross(wall.rotation*Vector3.forward,b-a).normalized*.007f;
                    wall.mesh.Face(a+edge,b+edge,b-edge,a-edge,colour,Enamel);
                }
                Line(1,1,4,3);Line(0,6,3,8);Line(1,16,4,11);
                Line(6,1,8,4);Line(11,0,11,6);Line(16,1,14,4);
                Line(6,6,16,6);Line(6,6,6,17);Line(16,6,16,17);Line(16,17,13,17);
                Line(6,10,16,10);Line(6,13,16,13);
                originX+=.25f;
                Line(3,4,1,10);Line(8,0,8,7);Line(8,7,6,12);Line(6,12,0,17);
                Line(15,3,11,8);Line(8,6,11,12);Line(11,12,17,17);
                originX+=.25f;
                Line(0,5,7,5);Line(4,0,4,17);Line(4,5,0,13);Line(4,7,7,11);
                Line(12,0,7,6);Line(12,0,17,6);Line(8,7,16,7);Line(12,7,12,16);
                Line(8,11,16,11);Line(6,16,17,16);
            }
        }
    }
}
