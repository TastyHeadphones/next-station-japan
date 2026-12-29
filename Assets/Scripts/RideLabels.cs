using System;
using System.Globalization;

namespace Shiosai
{
    // Display only. Never use a label to match, admit or moderate a passenger.
    // Keep spare numbers so the next arrival seldom inherits a recent chat name.
    public sealed class RideLabels
    {
        const int Last=99;
        readonly ulong[] users=new ulong[Last+1];
        readonly bool[] present=new bool[Last+1];
        int cursor;

        public void Suspend()=>Array.Clear(present,0,present.Length);

        // A new host may already know the room's numbers from its client.
        // Only fresh admissions make them active again. A new room starts empty.
        public void Reset(RideLabels room=null)
        {
            Suspend();
            cursor=room?.cursor??0;
            if(room==null)Array.Clear(users,0,users.Length);
            else Array.Copy(room.users,users,users.Length);
        }

        public void Leave(ulong user)
        {
            int slot=Array.IndexOf(users,user);
            if(slot>0)present[slot]=false;
        }

        static string Label(int n)=>"P"+n.ToString("00",CultureInfo.InvariantCulture);

        // Only accept a canonical number from the host. Older local hosts
        // may supply a connection ID or arbitrary text in Introduction.name.
        static int Number(string name)=>name is {Length:3} && name[0]=='P' &&
            name[1] is >= '0' and <= '9' && name[2] is >= '0' and <= '9'?
                (name[1]-'0')*10+name[2]-'0':0;

        public string Join(ulong user,string offered=null)
        {
            if(user==0)return null;
            int prior=Array.IndexOf(users,user);
            if(prior>0 && present[prior])return Label(prior);
            int slot=Number(offered);
            if(slot==0 || present[slot])slot=prior;
            if(slot<=0)
            {
                // Prefer unused numbers. After a long session, rotate through
                // inactive ones without changing any current passenger's name.
                for(int i=1;i<=Last;i++)
                {
                    int n=(cursor+i-1)%Last+1;
                    if(present[n])continue;
                    if(slot<=0 || users[n]==0)slot=n;
                    if(users[n]==0)break;
                }
                if(slot<=0)return null;
                cursor=slot;
            }
            if(prior>0 && slot!=prior)users[prior]=0;
            users[slot]=user;
            present[slot]=true;
            return Label(slot);
        }
    }
}
