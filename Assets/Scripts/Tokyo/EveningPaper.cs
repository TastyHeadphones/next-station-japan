using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    // A commuter folds the broadsheet twice to keep it inside one seat.
    // X is the reader's right. Print the front and reverse independently.
    public sealed partial class Commuter
    {
        Transform paper;
        bool newspaper;

        internal void ReadPaper(bool reading)
        {
            if(newspaper==reading)return;
            newspaper=reading;
            // Recycled hands may have just put away a route map.
            for(int i=0;i<count;i++)
                if(parts[i] is PassengerTailor.Part.LeftHand or PassengerTailor.Part.RightHand)
                    meshes[i].sharedMesh=Tailor.Get(style,HandPart(parts[i],grip));
            if(!paper)
            {
                paper=Root("夕刊",torso);
                paper.gameObject.layer=saloon?SaloonReflection.Layer:0;
                paper.gameObject.AddComponent<MeshFilter>().sharedMesh=Tailor.Paper;
                var renderer=paper.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=Tailor.Cloth;
                renderer.forceRenderingOff=CameraInside;
            }
            paper.gameObject.SetActive(reading);
        }

        void HoldPaper(float breath,float glance,float look)
        {
            // The wrists and sheet share the same reference frame. Raise the
            // page on an inhale while the eyes scan down the columns.
            paper.localPosition=new(look*.016f,.389f+.017f*breath,.414f+.015f*glance);
            paper.localRotation=Quaternion.Euler(13+glance*4,-look*5,glance*2);
            head.localRotation=Quaternion.Euler(14+breath*3,look*9,-glance*2);
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                // Keep the heel of the hand outside the 190 mm margin.
                var grip=new Vector3(sign*.211f,-.092f,-.018f);
                var palm=paper.localPosition+paper.localRotation*grip;
                Reach(i,palm-arms[i].localPosition,sign*9);
                var hand=arms[i].localRotation*wrists[i].localRotation;
                var pinch=paper.localRotation*Quaternion.Euler(-90,0,0);
                ReleaseFingers(i,0,Quaternion.Inverse(hand)*pinch);
            }
        }
    }

    internal static class EveningPaper
    {
        // Millimetres from the centre plane. Hands are fitted to the
        // same fold at mesh creation, including its asymmetric ripple.
        internal static float Depth(float a,float b)
        {
            float end=Mathf.Abs(a);
            float curl=5*b*b+8*b*b*b;
            return (1-end)*(35-5*end)+curl-4*Mathf.Abs(b)+2.7f*Mathf.Sin(a*9+b*3);
        }

        public static Mesh Fold()
        {
            var g=new ShowaMesh(Tailor.Cloth);
            const int strips=20,rows=12;
            for(int face=0;face<2;face++)
            for(int x=0;x<=strips;x++)
            for(int y=0;y<=rows;y++)
            {
                float u=x/(float)strips,v=y/(float)rows;
                float a=2*u-1,b=2*v-1;
                float end=Mathf.Abs(a);
                float z=Depth(a,b);
                float h=b*248+(1-end*end)*4-4*end*b*b;
                int n=g.PassengerPoint(new(a*190,h,z+(face==0?-.6f:.6f)),0xffffff,45);
                float margin=Mathf.Lerp(.002f,.998f,u);
                float s=face==0?1+margin:1-margin;
                g.PassengerUV(n,new(.5f*s,v));
                if(x==0 || y==0)continue;
                int lo=n-rows-2,hi=n-rows-1;
                if(face==0)
                {
                    g.PassengerTriangle(lo,hi,n);g.PassengerTriangle(lo,n,n-1);
                }
                else
                {
                    g.PassengerTriangle(lo,n,hi);g.PassengerTriangle(lo,n-1,n);
                }
            }
            g.PassengerFinish(0);
            return g.FinishMesh("折り畳んだ夕刊");
        }
    }
}
