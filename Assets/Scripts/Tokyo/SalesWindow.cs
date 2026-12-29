using UnityEngine;
using static Shiosai.Geometry;
using static Shiosai.ShowaMesh;

namespace Shiosai
{
    internal sealed partial class OtemachiStructure
    {
        Commuter seller,collector;
        float greeting;

        // Replace the middle ticket box with a manned gate of the same depth.
        // Both flanking lanes still admit a pedestrian and the ordinary crowd.
        void StaffedGate(Transform hall,Vector3 p)
        {
            collector=Commuter.TicketClerk(hall,finish,true);
            const int shell=0x766348;
            g.Box(p.x,.07f,p.z,.544f,.14f,.949f,0x514638,Steel);
            g.Box(p.x,.114f,p.z,.477f,.041f,.861f,0x312725,Timber);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(p.x+s*.236f,.51f,p.z,.045f,.826f,.899f,shell,Porcelain);
                g.Box(p.x+s*.238f,.926f,p.z,.064f,.042f,.914f,Nickel,Bright);
                g.Box(p.x,.529f,p.z+.423f*s,.531f,.823f,.058f,shell,Porcelain);
                g.Box(p.x,.95f,p.z+.418f*s,.553f,.041f,.112f,Aluminium,Bright);
                g.Box(p.x,.992f,p.z+.38f*s,.548f,.053f,.205f,0x4f3620,Timber);
                g.Box(p.x,1.022f,p.z+.38f*s,.468f,.011f,.166f,0x233c38,Grip);
                g.Box(p.x,.642f,p.z+.461f*s,.379f,.177f,.013f,0xe6d9bb,Enamel);
                Label(hall,"改  札",p.x,.642f,p.z+.475f*s,.114f,Black,s>0?180:0);
                for(int i=-1;i<=1;i+=2)
                    g.Box(p.x+.243f*i,.535f,p.z+.429f*s,.043f,.833f,.069f,Nickel,Bright);
            }
        }

        Transform stock;
        float attention;

        public void Serve(Vector3? visitor,double seconds,float elapsed)
        {
            var p=visitor??Vector3.zero;
            bool visible=p.y>3 && p.z>164 && p.z<199 && Mathf.Abs(p.x-212)<17;
            if(collector.Body.gameObject.activeSelf!=visible)collector.Body.gameObject.SetActive(visible);
            if(visible)
            {
                var offset=p-OtemachiPlan.TokyoGate;
                float check=Mathf.Sign(offset.x)*(1-Mathf.InverseLerp(.22f,1.66f,Mathf.Abs(offset.z+.52f)))*
                    (1-Mathf.InverseLerp(.83f,1.2f,Mathf.Abs(offset.x)));
                greeting=Mathf.MoveTowards(greeting,check,Time.deltaTime*4);
                collector.AtGate(OtemachiPlan.TokyoGate,seconds,greeting);
            }
            else greeting=0;
            if(seller.Body.gameObject.activeSelf!=visible)seller.Body.gameObject.SetActive(visible);
            bool give=visible && elapsed>=0 && elapsed<.88f;
            if(stock.gameObject.activeSelf!=give)stock.gameObject.SetActive(give);
            if(!visible){attention=0;return;}
            float near=1-Mathf.InverseLerp(1.7f,4.4f,Vector2.Distance(new(p.x,p.z),new(212,197.7f)));
            attention=Mathf.MoveTowards(attention,near,Time.deltaTime*2.3f);
            float issue=Mathf.SmoothStep(0,1,Mathf.Min(elapsed/.57f,(1.39f-elapsed)/.42f));
            seller.AtCounter(seconds,attention,issue);
            if(give)stock.position=seller.RightGrip+stock.parent.TransformVector(new Vector3(0,-.017f,-.046f));
        }

        void SalesWindow(Transform hall,float x,float z,int index)
        {
            const int green=0x27544c,brass=0xc9a575;
            // Recesses, sills, overlapping steel runners and thumb catches.
            void At(float dx,float y,float dz,float w,float h,float depth,int c,int kind=Steel)
                => g.Box(x+dx,y,z+dz,w,h,depth,c,kind);
            for(int side=-1;side<=1;side+=2)
            {
                At(side*.616f,1.69f,-.061f,.056f,1.31f,.19f,Nickel,Bright);
                At(side*.578f,1.69f,-.064f,.018f,1.31f,.159f,0x514b3c);
                At(side*.626f,1.69f,-.163f,.014f,1.31f,.017f,Aluminium,Bright);
                g.Tube(x+side*.617f,1.12f,z-.16f,.014f,.009f,brass);
            }
            At(0,2.2f,-.053f,1.23f,.256f,.186f,index==0?green:0x343a37,Enamel);
            At(0,2.06f,-.089f,1.25f,.036f,.184f,Aluminium,Bright);
            At(0,2.186f,-.157f,.309f,.191f,.025f,index==0?0xfff9df:0xc1b9a6,index==0?Backlit:Enamel);
            Label(hall,(index+3).ToString(),x,2.19f,z-.177f,.159f,Black);
            // Scalloped dark rubber change mat and a rolled stainless rim.
            At(0,1.059f,-.236f,.384f,.012f,.252f,Nickel,Bright);
            At(0,1.067f,-.236f,.359f,.005f,.228f,0x1d3730,Grip);
            for(int i=-12;i<=12;i++)At(i*.014f,1.071f,-.236f,.006f,.004f,.208f,0x35504a,Grip);
            for(int s=-1;s<=1;s+=2)At(.188f*s,1.071f,-.236f,.011f,.025f,.25f,Aluminium,Bright);
            if(index!=0)
            {
                At(0,1.548f,-.071f,1.155f,.997f,.104f,0x564f40);
                for(int row=0;row<21;row++)
                    At(0,1.086f+row*.0466f,-.133f,1.134f,.043f,.032f,0x9a927f,Steel);
                At(0,1.088f,-.157f,1.143f,.059f,.073f,Nickel,Bright);
                At(0,1.117f,-.203f,.214f,.033f,.044f,0x504535,Timber);
                At(0,1.612f,-.159f,.488f,.156f,.02f,0x4e4033,Timber);
                At(0,1.612f,-.174f,.466f,.134f,.012f,0xe7dccc,Ivory);
                Label(hall,"休  止  中",x,1.613f,z-.186f,.083f,0x8f352c);
                return;
            }
            seller=Commuter.TicketClerk(hall,finish);
            var slip=new ShowaMesh(finish);
            slip.Box(0,0,0,.0575f,.0013f,.025f,0xc2d2aa,Ivory);
            slip.Box(.002f,.0008f,0,.044f,.0004f,.009f,0x3f5041,Print);
            stock=slip.Bake("乗車券",hall);
            stock.localRotation=Quaternion.Euler(-18,-8,0);
            stock.gameObject.SetActive(false);
            At(0,1.019f,.14f,1.219f,.068f,.436f,0x826443,Timber);
            At(0,1.056f,.146f,1.02f,.006f,.387f,0x365249,Vinyl);
            At(0,1.921f,1.552f,1.276f,2.02f,.062f,0xada88a,Plaster);
            for(int i=-1;i<=1;i+=2)
            {
                At(i*.62f,1.7f,.76f,.062f,1.62f,1.641f,0xa49977,Plaster);
                At(i*.58f,1.126f,.82f,.024f,.125f,1.458f,0x633f28,Timber);
                At(i*.571f,1.522f,.603f,.019f,.489f,.476f,0x4f3e2b,Timber);
                At(i*.56f,1.53f,.604f,.01f,.457f,.434f,0xd3bf99,Ivory);
                At(i*.545f,1.71f,.605f,.019f,.06f,.414f,0x83392a,Enamel);
                for(int row=0;row<7;row++)
                    At(i*.55f,1.656f-.051f*row,.61f,.009f,.015f,.36f,0x544733);
                At(i*.58f,1.92f,.821f,.045f,.043f,1.471f,0x77593b,Timber);
                At(i*.576f,1.852f,.135f,.023f,.39f,.039f,Nickel,Bright);
            }
            At(0,2.124f,.786f,1.271f,.085f,1.531f,0x747668,Plaster);
            At(0,2.059f,.882f,.974f,.075f,.218f,0x58584b);
            for(int i=0;i<2;i++)
                g.Rod(new(x-.448f,2.011f,z+.84f+i*.084f),new(x+.448f,2.011f,z+.84f+i*.084f),.024f,0xfff9d7,Backlit,12);
            // Numbered drawers and racks of colour-sorted card blanks.
            At(-.152f,1.46f,1.407f,.859f,.883f,.198f,0x493a29,Timber);
            for(int r=0;r<9;r++)
            for(int k=0;k<7;k++)
            {
                float u=-.511f+.119f*k,v=1.112f+.09f*r;
                At(u,v,1.277f,.105f,.078f,.08f,0x7c5f3c,Timber);
                At(u,v+.014f,1.233f,.082f,.034f,.016f,r<3?0xb0bfad:r<6?0xe2cc9e:0xc6abab,Ivory);
                At(u,v-.014f,1.217f,.035f,.012f,.028f,brass,Bright);
            }
            At(.423f,1.676f,1.474f,.262f,.366f,.01f,0xe6d8be,Ivory);
            At(.423f,1.838f,1.465f,.269f,.052f,.025f,0x8f3421,Enamel);
            Label(hall,"10",x+.422f,1.739f,z+1.458f,.117f,Black);
            for(int i=0;i<5;i++)At(.423f,1.665f-.031f*i,1.463f,.211f,.008f,.004f,0x625341);
            // Cast base, left feed slot, date wheels, lever and turned handle.
            At(.391f,1.081f,.026f,.23f,.042f,.25f,0x20251f,Enamel);
            g.Panel(x+.416f,1.194f,z+.045f,.143f,.213f,.154f,.034f,green,Enamel);
            g.Panel(x+.385f,1.216f,z+.041f,.194f,.122f,.114f,.028f,0x3d6153,Enamel);
            At(.343f,1.127f,.037f,.161f,.012f,.161f,Nickel,Bright);
            g.Tube(x+.427f,1.228f,z-.044f,.055f,.035f,brass,Bright,18);
            g.Rod(new(x+.427f,1.226f,z-.079f),new(x+.519f,1.328f,z-.071f),.011f,Aluminium,Bright);
            g.Tube(x+.519f,1.328f,z-.119f,.103f,.02f,0x4c2b1b,Timber);
            At(.392f,1.178f,-.042f,.094f,.031f,.023f,0xe7d5ae,Ivory);
            Label(hall,"55.10. 1",x+.392f,1.178f,z-.061f,.016f,Black);
            // Painted fare card, enamel strip and Tokyo-end destination.
            At(-.404f,1.271f,-.205f,.317f,.416f,.031f,0x493420,Timber);
            At(-.404f,1.276f,-.225f,.294f,.388f,.015f,0xf1e4c2,Ivory);
            At(-.404f,1.416f,-.236f,.296f,.109f,.012f,0x973329,Enamel);
            At(-.404f,1.065f,-.218f,.347f,.023f,.19f,brass,Bright);
            Label(hall,"東 京",x-.404f,1.419f,z-.251f,.077f,White);
            Label(hall,"TOKYO",x-.404f,1.313f,z-.243f,.061f,Black);
            Label(hall,"80円",x-.404f,1.189f,z-.243f,.112f,Black);
            Label(hall,"発  売  中",x-.358f,2.186f,z-.161f,.078f,White);
            Label(hall,"OPEN",x+.358f,2.186f,z-.161f,.081f,White);
        }
    }
}
