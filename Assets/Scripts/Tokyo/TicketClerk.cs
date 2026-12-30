using UnityEngine;
using static Shiosai.Geometry;

namespace Shiosai
{
    public sealed partial class Commuter
    {
        const int Uniform=0x20334b, Braid=0xc6a15d;

        internal static Commuter TicketClerk(Transform hall,Material finish,bool gate=false)
        {
            var clerk=new Commuter(hall,Uniform,gate?3:2);
            string name=gate?"中川":"山田";
            clerk.Body.name="Ticket clerk • "+name;
            ClerkCap(clerk.head,finish);
            ClerkInsignia(clerk.torso,finish,name);
            foreach(var wrist in clerk.wrists)
            {
                // Follow the elliptical sleeve just above the cuff buttons.
                var cuff=new ShowaMesh(finish);
                for(int i=0;i<24;i++)
                {
                    Vector3 At(int j,float h)=>new(.0504f*Mathf.Sin(Tau*j/24),h,.056f*Mathf.Cos(Tau*j/24));
                    cuff.Face(At(i,-.179f),At(i+1,-.179f),At(i+1,-.174f),At(i,-.174f),Braid,ShowaMesh.Cloth);
                }
                cuff.Bake("Cuff braid",wrist);
            }
            clerk.AtCounter(0,0,0);
            return clerk;
        }

        // The face mesh looks along +Z. Cut the cap around the hair in
        // millimetres so the piping and brim retain smooth normals up close.
        static void ClerkCap(Transform skull,Material finish)
        {
            var g=new ShowaMesh(finish);
            const int leather=0x171a21, navy=0x19283c;
            void Quad(int a,int b,int c,int d)
            {
                g.PassengerTriangle(a,b,c);
                g.PassengerTriangle(a,c,d);
            }
            const int n=64;
            // A snug lower band, a soft overhanging crown and a rolled edge.
            // The raised front carries the badge above the retaining strap.
            void Ring(float w,float d,float h,float rise,int colour,int material,float darts=0)
            {
                int row=g.PassengerStart;
                for(int j=0;j<n;j++)
                {
                    float a=Tau*j/n,c=Mathf.Cos(a);
                    float fold=darts*(Mathf.Cos(8*a)+.28f*Mathf.Cos(13*a));
                    g.PassengerPoint(new((w-fold)*Mathf.Sin(a),h+rise*c,-8+(d-fold)*c),colour,material);
                }
                if(row==0)return;
                for(int j=0;j<n;j++)
                {
                    int a=row+j,b=row+(j+1)%n;
                    Quad(a-n,b-n,b,a);
                }
            }
            Ring(76,92,52,8,leather,ShowaMesh.Hide);
            Ring(94,116,50,8,leather,ShowaMesh.Hide);
            Ring(96,118,53,8,0x32333a,ShowaMesh.Hide);
            Ring(96,118,56,8,navy,ShowaMesh.Cloth);
            Ring(96,118,79,8,navy,ShowaMesh.Cloth);
            Ring(97,119,80,8,0x824343,ShowaMesh.Cloth);
            Ring(97,119,84,8,0x973a35,ShowaMesh.Cloth);
            Ring(96,118,85,8,Uniform,ShowaMesh.Cloth);
            Ring(96,118,94,8,navy,ShowaMesh.Cloth);
            Ring(100,121,103,10,0x152133,ShowaMesh.Cloth,1);
            Ring(113,132,124,16,Uniform,ShowaMesh.Cloth,2);
            Ring(118,139,138,21,0x283d54,ShowaMesh.Cloth,.5f);
            Ring(119,140,142,21,navy,ShowaMesh.Cloth);
            Ring(119,140,145,21,0x425167,ShowaMesh.Cloth);
            Ring(116,137,148,21,0x2d4159,ShowaMesh.Cloth);
            Ring(105,124,149,18,Uniform,ShowaMesh.Cloth);
            Ring(72,84,151,11,0x2b4059,ShowaMesh.Cloth);
            Ring(28,33,155,3,Uniform,ShowaMesh.Cloth);
            int last=g.PassengerStart-n;
            int centre=g.PassengerPoint(new(0,156,-8),Uniform,ShowaMesh.Cloth);
            for(int j=0;j<n;j++)g.PassengerTriangle(centre,last+j,last+(j+1)%n);

            // The visor is a bent shell with a bound edge and a low-gloss
            // underside. The chin strap sits on top, held by two brass studs.
            const int arc=40;
            void Sweep(float w,float d,float h,float camber,int colour,int material,bool begin=false)
            {
                int row=g.PassengerStart;
                for(int i=0;i<=arc;i++)
                {
                    float a=(2f*i/arc-1)*1.46f;
                    float c=Mathf.Cos(a);
                    g.PassengerPoint(new(w*Mathf.Sin(a),h+camber*c*c,-8+d*c),colour,material);
                    if(begin || i==0)continue;
                    int p=row+i;
                    Quad(p-arc-2,p-1,p,p-arc-1);
                }
            }
            Sweep(91,111,49,13,leather,ShowaMesh.Enamel,true);
            Sweep(98,139,48,11,0x222630,ShowaMesh.Enamel);
            Sweep(100,162,42,10,leather,ShowaMesh.Enamel);
            Sweep(100,164,42,10,0x43434a,ShowaMesh.Hide);
            Sweep(100,165,40,10,leather,ShowaMesh.Hide);
            Sweep(100,164,38,10,0x12151b,ShowaMesh.Hide);
            Sweep(91,111,45,13,0x15191b,ShowaMesh.Hide);
            Sweep(99,124,73,9,0x4f4942,ShowaMesh.Hide,true);
            Sweep(99,125,71,9,leather,ShowaMesh.Hide);
            Sweep(99,125,62,9,0x252227,ShowaMesh.Hide);
            Sweep(98,124,60,9,0x574f44,ShowaMesh.Hide);
            g.PassengerFinish(0);
            foreach(int s in new[]{-1,1})
            {
                g.Box(.052f*s,.069f,.099f,.006f,.016f,.004f,Braid,ShowaMesh.Bright,yaw:37*s);
                g.Rod(new(s*.093f,.067f,.009f),new(s*.102f,.067f,.009f),.008f,Braid,ShowaMesh.Bright,12,.006f);
            }
            var cap=g.Bake("Peaked cap",skull);

            // A fictional winged wheel in pressed brass and blue enamel.
            g.Tube(0,0,-.003f,.013f,.019f,0x8b652f,ShowaMesh.Bright,20);
            g.Tube(0,0,.004f,.002f,.016f,0x22384d,ShowaMesh.Enamel,20);
            g.Hoop(new(0,0,.005f),.0168f,.0019f,0xf0c676,ShowaMesh.Bright);
            for(int i=0;i<3;i++)
                g.Box(0,0,.006f,.031f,.0021f,.001f,Braid,ShowaMesh.Bright,roll:i*60);
            g.Tube(0,0,.007f,.005f,.0058f,0xffcf76,ShowaMesh.Bright,10);
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<3;i++)
                g.Box(s*(.030f-i*.002f),.009f-i*.0058f,-.001f,.032f-i*.005f,.0045f,.006f,
                    i==0?0xe4bf73:Braid,ShowaMesh.Bright,yaw:13*s,roll:13*s);
            g.Bake("Winged wheel",cap,new(0,.128f,.124f)).localRotation=Quaternion.Euler(28,0,0);
        }

        static void ClerkInsignia(Transform chest,Material finish,string name)
        {
            var g=new ShowaMesh(finish);
            // Brass fasteners and an enamel pin on the notched lapel.
            g.Tube(.005f,.145f,.129f,.008f,.0095f,Braid,ShowaMesh.Bright,12);
            g.Tube(.104f,.401f,.137f,.012f,.009f,Braid,ShowaMesh.Bright,14);
            g.Tube(.104f,.401f,.144f,.003f,.006f,0x952f2c,ShowaMesh.Enamel,12);
            g.Bake("Lapel pin",chest);
            g.Panel(0,0,0,.092f,.037f,.005f,.004f,0x725532,ShowaMesh.Bright);
            g.Panel(0,0,.003f,.089f,.034f,.003f,.003f,0xe7d6b3,ShowaMesh.Ivory);
            g.Panel(.032f,0,.005f,.019f,.030f,.002f,.002f,Uniform,ShowaMesh.Enamel);
            g.Hoop(new(.032f,0,.006f),.006f,.0012f,Braid,ShowaMesh.Bright);
            g.Box(.032f,0,.006f,.015f,.002f,.001f,Braid,ShowaMesh.Bright);
            var tag=g.Bake("Nameplate",chest,new(-.117f,.348f,.137f));
            tag.localRotation=Quaternion.Euler(2,-28,-3);
            Label(tag,name,-.010f,.001f,.0054f,.024f,0x272931,180,.063f);
        }

        internal void AtGate(Vector3 lane,double seconds,float greeting)
        {
            var hall=Body.parent;
            Ground(hall.TransformPoint(new Vector3(lane.x,0,lane.z+.06f)),hall.eulerAngles.y+180,false,
                seconds,38,0,1,0,0,0,0);
            float breath=Mathf.Sin((float)(seconds*1.47%Tau));
            float check=Mathf.Abs(greeting);
            float nod=11*check;
            torso.localRotation=Quaternion.Euler(3+.35f*breath+nod,-12*greeting,0);
            head.localRotation=Quaternion.Euler(breath,-22*greeting+5*breath,0);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                float reach=Mathf.Max(0,-side*greeting);
                var hand=new Vector3(side*(.127f+.204f*reach),1.071f+.095f*reach,.343f-.081f*reach);
                Reach(i,Quaternion.Inverse(torso.localRotation)*(hand/scale-hips.localPosition)-arms[i].localPosition,side*78);
            }
            FitSleeves();
        }

        internal void AtCounter(double seconds,float attention,float issue)
        {
            attention=Mathf.Clamp01(attention);
            issue=Mathf.Clamp01(issue);
            var hall=Body.parent;
            Ground(hall.TransformPoint(new Vector3(212,0,198.24f)),hall.eulerAngles.y+180,false,
                seconds,27,0,1,0,0,0,0);
            float breath=Mathf.Sin((float)(seconds*1.58%Tau));
            float scan=Mathf.Sin((float)(seconds*.72%Tau));
            float glance=Mathf.Sin((float)(seconds*.37%Tau));
            float lift=Mathf.Sin(issue*Mathf.PI);
            float greeting=4*attention*(1-attention)*(1-issue);
            float engaged=Mathf.Max(attention,issue);
            // Look up from the ledger, dip the head in greeting, then follow
            // the slip down to the tray. Keep the eyes up at full extension.
            float lean=3.8f+attention+4.3f*issue+2*greeting+.36f*breath;
            float turn=Mathf.Lerp(4*scan,-1.3f,engaged);
            torso.localRotation=Quaternion.Euler(lean,turn,.52f*glance);
            float pitch=Mathf.Lerp(12+4*glance,-1.5f,engaged)+7*greeting+12*lift+2*issue;
            float look=Mathf.Lerp(13*scan+6*glance,1.1f*scan,engaged)+6*lift;
            head.localRotation=Quaternion.Euler(pitch-lean+.62f*breath,look-turn,-1.2f*glance);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float hand=i==1?issue:0;
                float arc=i==1?lift:0;
                arms[i].localPosition=new(s*.20f,.431f+.029f*arc+.006f*hand,.012f+.028f*hand);
                // The padded mat is at 1.059 m. The curled fingers hang
                // 46 mm below the grip centre. Both hands stay planted on
                // the mat as the clerk shifts weight from foot to foot.
                var palm=i==1?
                    new Vector3(.145f-.085f*hand-.03f*arc,1.105f+.025f*hand+.115f*arc,.347f+.303f*hand):
                    new Vector3(-.120f,1.105f,.334f);
                var inverse=Quaternion.Inverse(torso.localRotation);
                var target=inverse*(palm/scale-hips.localPosition)-arms[i].localPosition;
                Reach(i,target,s*88);
                // Turn the elbow out about the shoulder-to-palm axis to
                // clear the desk edge without changing the grip position.
                var elbow=Quaternion.AngleAxis(s*(52*(1-hand)+6*arc),target)*arms[i].localRotation;
                arms[i].localRotation=elbow;
                var back=elbow*wrists[i].localPosition-target;
                var across=Vector3.Cross(inverse*Vector3.up*s,back);
                wrists[i].localRotation=Quaternion.Inverse(elbow)*Quaternion.LookRotation(across,back);
            }
            FitSleeves();
        }
    }
}
