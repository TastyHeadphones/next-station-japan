using UnityEngine;

namespace Shiosai
{
    public sealed partial class Journey
    {
        Peer managed;
        enum Decision { None, Transfer, Remove }
        Decision decision;

        void CloseManagement()
        {
            managed=null;
            decision=Decision.None;
        }

        bool CanTransfer(Peer p)=>Hosting && directory!=null && directory.Owner==directory.Self &&
            p.Seen && !p.Blocked && Time.unscaledTime-p.SeenAt<4 && CanLead(p.Info.user);

        // Pin the action to the identity that was on screen when it was chosen.
        // A row number and a reusable connection ID are both insufficient.
        public bool GiveHost(int id,ulong user)
        {
            if(!peers.TryGetValue(id,out Peer peer) || peer.Info.user!=user || !CanTransfer(peer) ||
                !directory.Transfer(user))return false;
            directory.SetReady(false);
            checkOwnerAt=0;
            return true;
        }

        void GroupManagement(float x,float y)
        {
            int id=managed.Info.id;
            if(!Hosting || !peers.TryGetValue(id,out Peer p) || p!=managed)
            {CloseManagement();return;}
            Center(p.Info.name,x+8,y+26,476,62,28,Mint);
            if(decision==Decision.None)
            {
                if(CanTransfer(p) && Button(L("giveHost"),x,y+137,492,60,true))decision=Decision.Transfer;
                if(Button(L("kick"),x,y+213,492,60))decision=Decision.Remove;
            }
            else
            {
                bool transfer=decision==Decision.Transfer;
                Center(L(transfer?"givingHost":"removing"),x,y+130,492,54,18);
                if(Button(L(transfer?"giveHost":"kick"),x,y+213,492,60,transfer,""))
                {
                    if(transfer)
                    {
                        if(!GiveHost(id,p.Info.user)){status="unavailable";Say(status);}
                    }
                    else if(directory==null || directory.Owner==directory.Self)net.Remove(id);
                    CloseManagement();
                    return;
                }
            }
            if(Button(L("cancel"),x,y+349,492,55,false,""))CloseManagement();
        }
    }
}
