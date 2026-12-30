using System;
using System.Collections.Generic;
using Mirror;

namespace Shiosai
{
    public struct VoiceConsent : NetworkMessage { public bool enabled; }
    public struct TextConsent : NetworkMessage { public bool enabled; }
    // Bind a filter to the identity introduced by the host. An old message can
    // arrive after a different person has been assigned the same connection ID.
    public struct PeerFilter : NetworkMessage { public int peer; public ulong user; public bool muted,blocked; }

    // Owned by the host. The sender always comes from the authenticated
    // connection, never from a client's message. No filter list is broadcast.
    public sealed class RidePrivacyPolicy
    {
        const int Burst=64, PerSecond=12;

        // Mirror can deliver several messages to the host in one frame.
        // Keep a small, capped credit per admission, never a queue of
        // messages. A backward clock must not refill it a second time.
        struct RelayBudget
        {
            double updated,used;

            public bool Take(double now,double spacing,int capacity)
            {
                if(!double.IsFinite(now) || now<updated)return false;
                used=Math.Max(0,used-(now-updated)/spacing);
                updated=now;
                // Allow for rounding when the exact refill instant falls
                // between two representable clock values.
                if(used>capacity-1+1e-8)return false;
                used++;
                return true;
            }
        }

        sealed class Passenger
        {
            public ulong User;
            public bool Voice,Text=true,TextConfirmed;
            public double Updated,Allowance=Burst;
            public RelayBudget Speech,Chat;
            public readonly Dictionary<int,PeerFilter> Filters=new();
        }
        readonly Dictionary<int,Passenger> passengers=new();

        public void Clear()=>passengers.Clear();

        public void Join(int id,ulong user)
        {
            Leave(id);
            passengers.Add(id,new Passenger{User=user});
        }

        public void Leave(int id)
        {
            if(!passengers.Remove(id))return;
            foreach(var other in passengers.Values)other.Filters.Remove(id);
        }

        // Charge once per incoming message. Every recipient still needs
        // independent permission at the instant the message is forwarded.
        public bool TryVoiceFrame(int id,double now)=>passengers.TryGetValue(id,out var sender) &&
            sender.Voice && sender.Speech.Take(now,.019,3);

        // Typed text and translated quick signals share the same budget.
        public bool TryChatLine(int id,double now)=>passengers.TryGetValue(id,out var sender) &&
            sender.Text && sender.Chat.Take(now,.65,2);

        // A full roster can arrive as one reliable batch. Never silently drop
        // a revocation. On a sustained flood close routing before disconnecting.
        bool TryChange(int id,double now,out Passenger p)
        {
            if(!passengers.TryGetValue(id,out p))return false;
            p.Allowance=Math.Min(Burst,p.Allowance+Math.Max(0,now-p.Updated)*PerSecond);
            p.Updated=now;
            if(p.Allowance>=1){p.Allowance--;return true;}
            Leave(id);
            return false;
        }

        public bool Update(int id,double now,VoiceConsent change)
        {
            if(!TryChange(id,now,out var p))return false;
            p.Voice=change.enabled;
            return true;
        }

        public bool Update(int id,double now,TextConsent change)
        {
            if(!TryChange(id,now,out var p))return false;
            p.Text=change.enabled;
            p.TextConfirmed=true;
            return true;
        }

        public bool Update(int id,double now,PeerFilter change)
        {
            if(!TryChange(id,now,out var p))return false;
            if(id!=change.peer && passengers.TryGetValue(change.peer,out var target) && target.User==change.user)
                p.Filters[change.peer]=change;
            return true;
        }

        // Both endpoints have to apply their saved filters to the current
        // identities first. Mute affects incoming communication only. A
        // block also stops live location, gestures and ticket sharing.
        static bool PairAllows(int from,int to,Passenger sender,Passenger recipient,bool communication)=>
            recipient.Filters.TryGetValue(from,out var incoming) && !incoming.blocked &&
            (!communication || !incoming.muted) &&
            sender.Filters.TryGetValue(to,out var outgoing) && !outgoing.blocked;

        public bool AllowsPose(int from,int to)=>from!=to &&
            passengers.TryGetValue(from,out var sender) && passengers.TryGetValue(to,out var recipient) &&
            PairAllows(from,to,sender,recipient,false);

        public bool Allows(int from,int to,bool voice)
        {
            if(!passengers.TryGetValue(from,out var sender) || !passengers.TryGetValue(to,out var recipient))return false;
            if(voice ? !sender.Voice || !recipient.Voice : !sender.Text || !recipient.Text)return false;
            if(from==to)return !voice; // Local text echo only.
            return PairAllows(from,to,sender,recipient,true);
        }

        // A body can still be drawn after precise directions have expired.
        // Voice always needs the shorter position lifetime, paired or not.
        // Use local receipt time. Speech packets never refresh a position.
        public static bool FreshVoicePosition(float seenAt,float now)=>
            seenAt>=0 && seenAt<=now && CompanionLink.Fresh(seenAt,now,true);

        public bool AllowsVoice(int from,int to,IReadOnlyDictionary<int,float> lastSeen,float now)=>
            Allows(from,to,true) &&
            lastSeen.TryGetValue(from,out float sent) && FreshVoicePosition(sent,now) &&
            lastSeen.TryGetValue(to,out float heard) && FreshVoicePosition(heard,now);

        // Requests share the moderation flood budget. The server binds the
        // sender to the admitted connection, even for a rejected invitation.
        internal bool TryCompanionRequest(int id,double now,out ulong user)
        {
            user=0;
            if(!TryChange(id,now,out var sender))return false;
            user=sender.User;
            return true;
        }

        // Text routing has a default. A pairing requires an explicit update
        // from each participant and permission to communicate in both directions.
        internal bool CanPair(int a,ulong first,int b,ulong second)=>
            a!=b && first!=0 && second!=0 && first!=second &&
            passengers.TryGetValue(a,out var sender) && sender.User==first && sender.TextConfirmed &&
            passengers.TryGetValue(b,out var target) && target.User==second && target.TextConfirmed &&
            Allows(a,b,false) && Allows(b,a,false);
    }
}
