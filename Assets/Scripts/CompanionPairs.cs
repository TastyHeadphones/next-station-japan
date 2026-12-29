using System;
using System.Collections.Generic;
using Mirror;

namespace Shiosai
{
    public enum CompanionAction : byte { Invite, Accept, End }
    public enum CompanionState : byte { None, Sent, Received, Paired, Unavailable }
    public struct CompanionRequest : NetworkMessage
    {
        public int peer;
        public ulong user;
        public CompanionAction action;
        public uint token;
    }
    public struct CompanionNotice : NetworkMessage
    {
        public int peer;
        public ulong user;
        public CompanionState state;
        public uint token;
    }

    // A single authority handles both participants in one transaction. There
    // can be at most eight links in a room, including pending invitations.
    public sealed class CompanionPairs
    {
        sealed class Link
        {
            public int From,To;
            public ulong Sender,Recipient;
            public uint Token;
            public double Deadline;
            public bool Paired;
        }

        readonly RidePrivacyPolicy privacy;
        readonly Action<int,ulong,CompanionNotice> deliver;
        readonly List<Link> links=new();
        // Short-lived cooldowns are bound to users across reconnects. A zero
        // destination limits attempts across the entire roster.
        readonly List<(ulong from,ulong to,double until)> cooldowns=new();
        uint sequence=unchecked((uint)Guid.NewGuid().GetHashCode());

        public CompanionPairs(RidePrivacyPolicy policy,Action<int,ulong,CompanionNotice> send)
        {
            privacy=policy;
            deliver=send;
        }

        Link Find(int id)
        {
            foreach(var link in links)
                if(id==link.From || id==link.To)return link;
            return null;
        }

        void Notify(Link link,CompanionState first,CompanionState second)
        {
            deliver(link.From,link.Sender,new CompanionNotice {
                peer=link.To,user=link.Recipient,state=first,token=link.Token
            });
            deliver(link.To,link.Recipient,new CompanionNotice {
                peer=link.From,user=link.Sender,state=second,token=link.Token
            });
        }

        bool Cooling(ulong from,ulong to)
        {
            foreach(var c in cooldowns)
                if(c.from==from && c.to==to)return true;
            return false;
        }

        void End(Link link,double now,int? endedBy)
        {
            links.Remove(link);
            // A declined, withdrawn or expired invitation cannot be repeated.
            // After a pairing the passenger who ended it can choose to reconnect.
            if(!link.Paired || endedBy!=link.From)
                cooldowns.Add((link.Sender,link.Recipient,now+30));
            if(link.Paired && endedBy!=link.To)
                cooldowns.Add((link.Recipient,link.Sender,now+30));
            Notify(link,CompanionState.None,CompanionState.None);
        }

        // Check the deadline on receipt as well as during the normal room tick.
        // A consent change between Invite and Accept takes effect immediately.
        public void Tick(double now,int? changed=null)
        {
            for(int i=cooldowns.Count-1;i>=0;i--)
                if(now>=cooldowns[i].until)cooldowns.RemoveAt(i);
            for(int i=links.Count-1;i>=0;i--)
            {
                var link=links[i];
                if(!link.Paired && now>=link.Deadline ||
                    !privacy.CanPair(link.From,link.Sender,link.To,link.Recipient))
                    End(link,now,changed);
            }
        }

        bool Invite(int id,ulong user,CompanionRequest request,double now)
        {
            if(Cooling(user,0))return false;
            cooldowns.Add((user,0,now+2));
            if(request.token!=0 || Find(id)!=null || Find(request.peer)!=null ||
                Cooling(user,request.user) || !privacy.CanPair(id,user,request.peer,request.user))return false;
            // A token only identifies this invitation. Identity and direction
            // are independently checked on every response.
            sequence=unchecked(sequence+1);
            if(sequence==0)sequence=1;
            var link=new Link {From=id,To=request.peer,Sender=user,Recipient=request.user,
                Deadline=now+30,Token=sequence};
            links.Add(link);
            Notify(link,CompanionState.Sent,CompanionState.Received);
            return true;
        }

        // False means an inadmissible connection or a flood. Ordinary refusals
        // echo only the caller's own target, with no hint about its availability.
        public bool Request(int id,CompanionRequest request,double now)
        {
            if(!privacy.TryCompanionRequest(id,now,out var user))
            {
                Tick(now);
                return false;
            }
            Tick(now);
            if(request.action==CompanionAction.Invite)
            {
                if(!Invite(id,user,request,now))
                    deliver(id,user,new CompanionNotice {
                        peer=request.peer,user=request.user,state=CompanionState.Unavailable
                    });
                return true;
            }
            var link=Find(id);
            if(link==null || request.token!=link.Token)return true;
            bool invited=id==link.To;
            if(request.peer!=(invited?link.From:link.To) ||
               request.user!=(invited?link.Sender:link.Recipient))return true;
            if(request.action==CompanionAction.End)End(link,now,id);
            else if(request.action==CompanionAction.Accept && invited && !link.Paired)
            {
                link.Paired=true;
                // An explicitly accepted reverse invitation supersedes a
                // previous decline. The general sender throttle still applies.
                for(int i=cooldowns.Count-1;i>=0;i--)
                    if(cooldowns[i].from==link.Recipient && cooldowns[i].to==link.Sender)
                        cooldowns.RemoveAt(i);
                Notify(link,CompanionState.Paired,CompanionState.Paired);
            }
            return true;
        }
    }
}
