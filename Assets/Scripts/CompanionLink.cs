namespace Shiosai
{
    // A native press can survive several repaints. The controller may
    // instead dispatch during Layout, before a replacement is visible.
    // Bind each action to the actual admission object, not its reusable ID.
    public struct CompanionInput<T> where T:class
    {
        T passenger;
        (CompanionState state,uint token,bool accepting,int page) action;
        int painted;
        bool shown;

        public bool Observe(T current,CompanionLink link,int page,int frame,bool repaint,bool held)
        {
            var next=(link.State,link.Token,link.Accepting,page);
            bool same=shown && ReferenceEquals(passenger,current) && action==next &&
                (frame==painted || frame==unchecked(painted+1));
            if(repaint)
            {
                // Never rearm a replacement under a held mouse, even if
                // the original passenger returns to the same row.
                if(held && !same)this=default;
                else
                {
                    passenger=current;
                    action=next;
                    painted=frame;
                    shown=true;
                }
            }
            return same;
        }

        public void Forget(T departing)
        {
            if(ReferenceEquals(passenger,departing))this=default;
        }
    }

    // One invitation per connection. A recycled connection ID, a stale reply
    // or an unsolicited server confirmation must never enable a marker.
    public sealed class CompanionLink
    {
        public CompanionState State { get;private set; }
        public int Peer { get;private set; }=-1;
        public ulong User { get;private set; }
        public uint Token { get;private set; }
        public bool Accepting { get;private set; }

        // A roster entry can outlive precise shared directions. Compare the
        // timestamp to the cutoff at the same precision. Mono can otherwise
        // compare a rounded float field to a wider intermediate result.
        public static bool Fresh(float seenAt,float now,bool paired)=>
            seenAt>(float)(now-(paired?1.5f:4f));

        public void Clear()
        {
            State=CompanionState.None;
            Peer=-1;
            User=Token=0;
            Accepting=false;
        }

        public bool Matches(int id,ulong user)=>State!=CompanionState.None && Peer==id && user==User;

        public bool Invite(int id,ulong user)
        {
            if(State!=CompanionState.None || user==0)return false;
            Peer=id;
            User=user;
            State=CompanionState.Sent;
            return true;
        }

        public bool Accept()
        {
            if(State!=CompanionState.Received || Accepting)return false;
            Accepting=true;
            return true;
        }

        // Notice identity has already been checked against the live roster.
        // Two passengers can press Invite at once. The first request accepted
        // by the server wins and the recipient still has to opt in.
        public bool Apply(CompanionNotice n)
        {
            if(n.user==0)return false;
            if(n.state==CompanionState.Received && n.token!=0 &&
                (State==CompanionState.None || State==CompanionState.Sent && Token==0))
            {
                Peer=n.peer;
                User=n.user;
                Token=n.token;
                State=n.state;
                return true;
            }
            if(!Matches(n.peer,n.user))return false;
            if(State==CompanionState.Sent && Token==0)
            {
                if(n.state==CompanionState.Unavailable && n.token==0){Clear();return true;}
                if(n.state!=CompanionState.Sent || n.token==0)return false;
                Token=n.token;
                return true;
            }
            if(Token==0 || Token!=n.token)return false;
            if(n.state==CompanionState.None){Clear();return true;}
            if(n.state!=CompanionState.Paired || State!=CompanionState.Sent && !Accepting)return false;
            State=CompanionState.Paired;
            Accepting=false;
            return true;
        }
    }
}
