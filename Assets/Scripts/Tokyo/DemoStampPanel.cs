using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using Steamworks;

namespace Shiosai
{
    public sealed partial class Journey
    {
        DemoStampPlan demoOffer;
        bool reviewingDemo;
        string demoNotice,demoRecipient;
        int reviewFrame,demoMask,copiedCount,demoFocus,demoKeyFrame;
        DemoStampPlan demoChoice;

        // A delayed cloud read can add a ticket or a seaside stamp mid-review.
        // Never reinterpret an old checkbox index against the new list.
        bool ReviewStillCurrent()
        {
            if(demoOffer!=null && demoOffer.CurrentFor(journal,Rider.Stamps))return true;
            CancelDemoReview();
            demoOffer=null;
            demoNotice="demoImportFailed";
            return false;
        }

        void ToggleDemoStamp(int index)
        {
            if(!reviewingDemo || !ReviewStillCurrent() || (uint)index>=(uint)demoOffer.Count)return;
            demoMask^=1<<index;
            demoChoice=demoOffer.Selected(journal,demoMask);
            menuPad.ClearActions();
        }

        void ResetDemoSelection()
        {
            // A demo save may contain several people's progress, even when
            // only one stamp remains. No previous review grants permission.
            demoMask=0;
            demoChoice=null;
            demoFocus=-1;
        }

        void DemoStampKey(int direction,bool vertical=false)
        {
            if(!reviewingDemo || !ReviewStillCurrent())return;
            if(direction==0 && demoFocus>=0)ToggleDemoStamp(demoFocus);
            else demoFocus=demoOffer.MoveFocus(demoFocus,direction,vertical);
            menuPad.ClearActions();
        }

        void DemoStampKeys()
        {
            // OnGUI may lay out the same frame several times. Consume a key
            // edge once, and never select on the frame that opens the card.
            if(Event.current.type!=EventType.Layout || demoKeyFrame==Time.frameCount ||
               Time.frameCount<=reviewFrame || !Application.isFocused || overlayActive ||
               GUIUtility.hotControl!=0)return;
            demoKeyFrame=Time.frameCount;
            if(Press(Key.Tab))DemoStampKey(Down(Key.LeftShift)||Down(Key.RightShift)?-1:1);
            else if(Press(Key.LeftArrow))DemoStampKey(-1);
            else if(Press(Key.RightArrow))DemoStampKey(1);
            else if(Press(Key.UpArrow))DemoStampKey(-1,true);
            else if(Press(Key.DownArrow))DemoStampKey(1,true);
            else if(Press(Key.Space))DemoStampKey(0);
        }

        // No source lookup in the demo, multiplayer lab, Playtest, a sample,
        // a Steam test profile, an ongoing trip or a lobby. On Steam, require
        // the live account to match the profile selected during launch.
        bool CanCopyDemo()
        {
#if NSJ_STEAM_PLAYTEST || NSJ_OTEMACHI_DEMO || NSJ_NETWORK_LAB
            return false;
#else
            if(Playing || SharedClock || localTest || InLobby || HasInvitation || overlayActive ||
               SampleTrip.Active || journal==null || journal.Tickets.Length!=TransferTickets.Total)return false;
            if(!steam)return profilePrefix=="";
            if(progress==null || !SteamUser.BLoggedOn())return false;
            ulong id=SteamUser.GetSteamID().m_SteamID;
            return id!=0 && profilePrefix=="Steam."+id.ToString(CultureInfo.InvariantCulture)+".";
#endif
        }

        DemoStampPlan ReadDemoOffer()
        {
#if NSJ_STEAM_PLAYTEST || NSJ_OTEMACHI_DEMO || NSJ_NETWORK_LAB
            return null;
#else
            if(!CanCopyDemo())return null;
            const string source="OtemachiDemo";
            return DemoStampPlan.Preview(journal,Rider.Stamps,
                i=>PlayerPrefs.GetString(source+"TokyoJournal1"+(i==0?"":"."+i.ToString(CultureInfo.InvariantCulture))),
                PlayerPrefs.GetInt(source+"Stamps",0));
#endif
        }

        void SetDemoOffer(bool open)
        {
            reviewingDemo=false;
            ResetDemoSelection();
            demoNotice=demoRecipient=null;
            demoOffer=open?ReadDemoOffer():null;
        }

        void ReviewDemoStamps()
        {
            if(Page!=Page.Journal || reviewingDemo || demoOffer==null)return;
            demoOffer=ReadDemoOffer();
            if(demoOffer==null)return;
            demoRecipient=steam?PassengerName(SteamFriends.GetPersonaName()):L("demoImportOffline");
            ResetDemoSelection();
            reviewFrame=Time.frameCount;
            reviewingDemo=true;
            menuPad.ClearActions();
            GUIFocusReset();
        }

        void CancelDemoReview()
        {
            reviewingDemo=false;
            ResetDemoSelection();
            demoRecipient=null;
            menuPad.ClearActions();
            GUIFocusReset();
        }

        void ConfirmDemoStamps()
        {
            if(Page!=Page.Journal || !reviewingDemo || Time.frameCount<=reviewFrame || !ReviewStillCurrent())return;
            var snapshot=demoOffer;
            var offer=demoChoice;
            if(offer==null)return;
            CancelDemoReview();
            demoNotice="demoImportFailed";
            demoOffer=null;
            if(!snapshot.Matches(ReadDemoOffer()))return;
            try
            {
                if(!offer.Apply(journal,Rider,SaveDemoStamps))return;
            }
            catch(PlayerPrefsException){return;}
            copiedCount=offer.Count;
            demoNotice="demoImportDone";
            if(offer.Source.Length>0)progress?.RequestJournal();
            if(offer.AddedBits!=0)progress?.RequestPassport();
            progress?.Tick(Rider,journal,Time.unscaledTimeAsDouble);
            demoOffer=ReadDemoOffer();
        }

        void SaveDemoStamps(string book,int bits)
        {
            string key=Profile("Stamps");
            // Preserve opaque slots from a later build. Recheck the destination
            // in case it changed after loading. Never write into a demo key.
            var disk=new TravelJournal(Network1980);
            int slot=disk.LoadLocal(i=>PlayerPrefs.GetString(LocalJournalKey(i)));
            if(LocalJournalKey(slot)!=journalKey || disk.PreviewMerge(book)!=book ||
               (PlayerPrefs.GetInt(key,0)&~bits)!=0)throw new PlayerPrefsException("Progress changed");
            bool hadBook=PlayerPrefs.HasKey(journalKey),hadBits=PlayerPrefs.HasKey(key);
            string oldBook=PlayerPrefs.GetString(journalKey);
            int oldBits=PlayerPrefs.GetInt(key,0);
            DemoStampPlan.SaveChanges(
                bits==Rider.Stamps?null:()=>PlayerPrefs.SetInt(key,bits),
                book==journal.Export()?null:()=>PlayerPrefs.SetString(journalKey,book),
                PlayerPrefs.Save,
                ()=>{if(hadBits)PlayerPrefs.SetInt(key,oldBits);else PlayerPrefs.DeleteKey(key);},
                ()=>{if(hadBook)PlayerPrefs.SetString(journalKey,oldBook);else PlayerPrefs.DeleteKey(journalKey);});
        }

        void DemoReviewPanel()
        {
            if(!ReviewStillCurrent())return;
            DemoStampKeys();
            float x=(width-1004)*.5f,y=(height-730)*.5f;
            const int Ink=0x293536,Tan=0xe8dbc0,Teal=0x11665b;
            var plan=demoOffer;
            Box(x+4,y+7,1004,637,0x0a0c0d,.54f,9);
            Box(x,y,1004,637,Linen,1,9);
            Box(x,y,1004,8,Rust,1,4);
            Write(L("demoImportTitle"),x+35,y+22,709,51,34,Ink,true);
            Right(L("demoImportNew"),x+750,y+24,216,44,18,Teal);
            Write(L("demoImportShared"),x+36,y+79,414,39,19,Ink,true);
            Center("→",x+475,y+79,54,39,26,Rust);
            Right(steam?"Steam   ·   "+demoRecipient:demoRecipient,x+546,y+79,421,39,19,Ink);
            Explanation(L("demoImportTip"),x+45,y+124,914,59,Ink);
            Box(x+34,y+193,936,316,Tan,1,5);
            int index=0;
            for(int row=0;row<5;row++)
            {
                float top=y+203+row*60;
                if(row!=0)Box(x+55,top-3,893,1,0xcabea6);
                string key=row switch {0=>"demoImportServices",1=>"tickets",2=>"tour",3=>"demoImportPaper",_=>"route"};
                Write(L(key),x+55,top+1,245,51,19,Ink,true);
                int slot=0,count=0;
                while(index<plan.Count && plan.Marks[index].Row==row)
                {
                    var item=plan.Marks[index];
                    bool selected=(demoMask&(1<<index))!=0;
                    if(selected)count++;
                    float a=x+314+slot*70,b=top+5;
                    Rect area=R(a,b,63,43);
                    bool over=area.Contains(MenuPointer);
                    if(demoFocus==index)Box(a-3,b-3,69,49,Rust,1,7);
                    Box(a,b,63,43,selected?Teal:0xb4a583,1,5);
                    if(!selected)Box(a+2,b+2,59,39,Linen,1,4);
                    if(over)Box(a+6,b+38,51,3,selected?Brass:Rust);
                    // One-off marks already have a translated row label. Only
                    // the other rows need a service code or a ticket number.
                    bool single=row is 2 or 3;
                    float check=single?a+16:a;
                    if(selected)
                    {
                        // Keep a checkmark legible even without colour or a symbol font.
                        for(int k=0;k<6;k++)Box(check+6+k,b+21+k,2.7f,2.7f,Paper);
                        for(int k=0;k<11;k++)Box(check+11+k,b+26-k,2.7f,2.7f,Paper);
                    }
                    else
                    {
                        Box(check+8,b+15,14,14,Ink,1,2);
                        Box(check+10,b+17,10,10,Linen,1,1);
                    }
                    if(!single)Center(item.Label,a+22,b,36,43,20,selected?Paper:Ink);
                    if(MenuButton(area,GUIContent.none,GUIStyle.none))
                    {
                        demoFocus=-1;
                        ToggleDemoStamp(index);
                    }
                    slot++;index++;
                }
                if(slot==0)Write("—",x+332,top,75,52,19,0x837f72);
                if(row==0)
                {
                    int total=Network1980.Lines.Count;
                    Right(journal.Count+"/"+total+"   →   "+(journal.Count+count)+"/"+total,x+596,top,218,52,19,Ink);
                }
                if(row==1 && slot==1)InkStamp(plan.FirstTicket,x+708,top-1,53,count>0?Rust:0x837f72);
                if(row==3 && count>0 && Event.current.type==EventType.Repaint)Card(2,x+730,top+3,104);
                Right(count==0?"—":"+ "+count,x+868,top,74,52,21,count==0?0x837f72:Teal);
            }
            for(int i=0;i<64;i++)Box(x+24+i*15,y+528,8,2,0xb4a68b);
            if(!menuPad.Active || demoFocus>=0)
            {
                Box(x+426,y+513,152,30,Linen);
                Center("Tab   →   Space",x+430,y+513,144,30,16,Ink);
            }
            Explanation(L(steam?"demoImportWarn":"demoImportLocal"),x+45,y+541,914,77,0x752820);
            if(TicketButton(L("cancel"),x,y+660,354,64,false,"‹")){CancelDemoReview();return;}
            if(demoChoice==null)
            {
                Box(x+367,y+660,637,64,Charcoal,.86f,5);
                Center(L("demoImportNone"),x+382,y+660,607,64,19,Fog);
            }
            else if(TicketButton(L("demoImportAccept")+"   ·   "+demoChoice.Count,x+367,y+660,637,64,true,
                                  menuPad.Active?"A":"Enter"))ConfirmDemoStamps();
        }
    }
}
