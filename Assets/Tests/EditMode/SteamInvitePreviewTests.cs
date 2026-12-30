using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Steamworks;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class SteamInvitePreviewTests
    {
        const string Flag="+connect_lobby";

        [TestCase("preview","blocked",true)]
        [TestCase("preview","closed",true)]
        [TestCase("preview","expired",true)]
        [TestCase("card","blocked",true)]
        [TestCase("card","closed",true)]
        [TestCase("card","expired",true)]
        [TestCase("checking","blocked",true)]
        [TestCase("checking","closed",true)]
        [TestCase("checking","expired",true)]
        [TestCase("preview","live",false)]
        [TestCase("card","live",false)]
        [TestCase("checking","live",false)]
        public void AnotherFriendCanOfferOnlyAfterTheOldInvitationEnds(string stage,string reason,bool replace)
        {
            // Run the callback decisions in a single batch before TickNetwork.
            // Stop immediately before the native RequestLobbyData call.
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Same frame invitations");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            FieldInfo Field(string name)=>typeof(Journey).GetField(name,flags);
            object Call(string name,params object[] args)=>typeof(Journey).GetMethod(name,flags).Invoke(game,args);
            void UpdateLobby(ulong room,ulong member,bool success)=>Call("LobbyDataChanged",
                new LobbyDataUpdate_t{m_ulSteamIDLobby=room,m_ulSteamIDMember=member,m_bSuccess=(byte)(success?1:0)});
            try
            {
                typeof(Journey).GetProperty("Page").SetValue(game,Page.Together);
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                var preview=(SteamInvitePreview)Field("invitePreview").GetValue(game);
                var check=(SteamInviteCheck)Field("inviteCheck").GetValue(game);
                var flow=(SteamLobbyFlow)Field("room").GetValue(game);
                if(stage=="preview")Assert.True(preview.Begin(41,73,1));
                else Call("PresentInvitation",new CSteamID(41),new CSteamID(73),true,1d);
                if(stage=="checking")check.Begin(41,1);
                Field("online").SetValue(game,true);
                Field("lobby").SetValue(game,new CSteamID(30));
                flow.Enter(SteamLobbyFlow.Stage.Online,1);
                // Neither a different room nor a member status is a closure.
                UpdateLobby(42,42,false);
                UpdateLobby(41,73,false);
                if(reason=="closed")UpdateLobby(41,0,false);
                if(reason=="blocked")((List<ulong>)Field("blockedUsers").GetValue(game)).Add(73);
                UpdateLobby(41,41,true);
                double now=reason=="expired"?(stage=="card"?91:11):2;
                Assert.AreEqual(replace,Call("BeginInvitationPreview",new CSteamID(42),new CSteamID(74),now));
                Assert.AreEqual(SteamLobbyFlow.Stage.Online,flow.State);
                Assert.IsTrue(game.Online);
                Assert.AreEqual(new CSteamID(30),Field("lobby").GetValue(game));
                Assert.AreEqual(CSteamID.Nil,Field("joining").GetValue(game));
                if(!replace)
                {
                    Assert.AreEqual(stage=="checking",check.Pending);
                    if(stage=="preview")Assert.AreEqual(73UL,preview.Sender);
                    else Assert.AreEqual(new CSteamID(73),Field("inviter").GetValue(game));
                    return;
                }
                Assert.IsFalse(check.Pending,"Acceptance never follows a replacement.");
                Assert.AreEqual(CSteamID.Nil,Field("invited").GetValue(game));
                Assert.AreEqual(74UL,preview.Sender);
                Assert.AreEqual(42UL,preview.Target);
                UpdateLobby(41,41,true);
                Assert.IsFalse(preview.Resolve(now+.1,_=>true,out _,out _));
                UpdateLobby(42,42,true);
                Assert.IsTrue(preview.Resolve(now+.2,id=>id==42,out var world,out var problem));
                Assert.AreEqual(true,world);
                Assert.IsNull(problem);
                if(reason=="blocked")Assert.IsFalse(preview.Begin(41,0,now+1),"Keep the anonymous echo guard.");
            }
            finally {Object.DestroyImmediate(root);}
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AClosedOfferRetiresWithoutASecondClickOrAJoin(bool blocked)
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Closed Steam room");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            FieldInfo Field(string name)=>typeof(Journey).GetField(name,flags);
            void Call(string name,params object[] args)=>typeof(Journey).GetMethod(name,flags).Invoke(game,args);
            try
            {
                typeof(Journey).GetProperty("Page").SetValue(game,Page.Together);
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                double now=Time.unscaledTimeAsDouble;
                Call("PresentInvitation",new CSteamID(41),new CSteamID(73),false,now);
                Call("LobbyDataChanged",new LobbyDataUpdate_t{m_ulSteamIDLobby=41,m_ulSteamIDMember=41});
                if(blocked)((List<ulong>)Field("blockedUsers").GetValue(game)).Add(73);
                Call("TickNetwork");
                Assert.AreEqual(CSteamID.Nil,Field("invited").GetValue(game));
                Assert.AreEqual(CSteamID.Nil,Field("joining").GetValue(game));
                Assert.AreEqual(Page.Together,game.Page);
                var preview=(SteamInvitePreview)Field("invitePreview").GetValue(game);
                Assert.AreEqual(blocked?null:"rideClosed",preview.Notice(now+1));
                Assert.IsNull(preview.Notice(now+7));
            }
            finally {Object.DestroyImmediate(root);}
        }

        [TestCase("offered")]
        [TestCase("checking")]
        [TestCase("reply queued")]
        [TestCase("page closed")]
        [TestCase("declined")]
        public void AnInvitationOverSafetyCannotOutliveOneBackAction(string moment)
        {
            // Drive the actual panel and Back path on an inactive Journey.
            // Simulate the metadata request and callback without Steam.
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Invitation over Safety");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            var previousLock=Cursor.lockState;
            bool visible=Cursor.visible;
            void SetPage(Page page)=>typeof(Journey).GetProperty("Page").SetValue(game,page);
            FieldInfo Field(string name)=>typeof(Journey).GetField(name,flags);
            void Call(string name,params object[] args)=>typeof(Journey).GetMethod(name,flags).Invoke(game,args);
            try
            {
                SetPage(Page.Together);
                Field("safetyOpen").SetValue(game,true);
                Field("TokyoLobby").SetValue(game,false);
                var matches=(List<CSteamID>)Field("matches").GetValue(game);
                matches.Add(new CSteamID(77));
                var check=(SteamInviteCheck)Field("inviteCheck").GetValue(game);
                Call("PresentInvitation",new CSteamID(41),new CSteamID(73),true,1d);
                Assert.AreEqual(new CSteamID(41),Field("invited").GetValue(game));
                Assert.AreEqual(false,Field("safetyOpen").GetValue(game));
                if(moment=="declined")
                {
                    Call("AnswerInvite",false);
                    Assert.AreEqual(Page.Together,game.Page);
                    Assert.AreEqual(false,Field("TokyoLobby").GetValue(game));
                    CollectionAssert.AreEqual(new[]{new CSteamID(77)},matches);
                }
                else
                {
                    if(moment!="offered")check.Begin(41,2);
                    if(moment is "reply queued" or "page closed")check.Observe(41,41,true);
                    if(moment=="page closed")
                    {
                        SetPage(Page.Title);
                        Call("CheckInvitation",3d);
                    }
                    else Call("Back");
                    Assert.AreEqual(Page.Title,game.Page);
                }
                Assert.AreEqual(CSteamID.Nil,Field("invited").GetValue(game));
                Assert.AreEqual(CSteamID.Nil,Field("joining").GetValue(game));
                Assert.IsFalse(check.Pending);
                check.Observe(41,41,true);
                Assert.IsFalse(check.Resolve(4,out _),"Late callback cannot complete a cancelled join");
            }
            finally
            {
                Cursor.lockState=previousLock;
                Cursor.visible=visible;
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void BrowsePressBeforeSteamCallbackCannotAcceptAnUnseenInvitation()
        {
            var card=new SteamInviteInput();
            var pad=new MenuPadCursor();
            Rect view=new(0,0,1330,820);
            float x=view.center.x-280+34,y=view.center.y-350+98;
            Rect browse=new(x+250,y+116,242,46),accept=new(x,y+130,492,58);
            pad.Enter(Page.Together,view,true);
            for(int i=0;i<60 && !(browse.Contains(pad.Position) && accept.Contains(pad.Position));i++)
            {
                Vector2 delta=new Vector2(browse.center.x,y+146)-pad.Position;
                pad.Tick(view,1f/60,new Vector2(delta.x,-delta.y).normalized,default,0,false,false);
            }
            Assert.IsTrue(browse.Contains(pad.Position) && accept.Contains(pad.Position));
            Assert.IsTrue(card.Observe(0,0,null,false,false,20,true,false));
            void Press()=>pad.Tick(view,1f/60,default,default,0,true,false);
            Press();
            // Layout runs before the first repaint with the new offer.
            bool armed=card.Observe(72,88,true,false,false,21,false,false);
            Assert.IsFalse(armed);
            if(!armed)pad.ClearActions();
            Assert.IsFalse(card.Observe(72,88,true,false,false,21,true,false));
            Assert.IsFalse(pad.Select(accept));
            Press();
            Assert.IsTrue(card.Observe(72,88,true,false,false,22,false,false));
            Assert.IsTrue(pad.Select(accept),"A fresh press on the displayed offer works.");
        }

        [Test]
        public void LateInviterCannotInheritAMousePressOnAnAnonymousCard()
        {
            var card=new SteamInviteInput();
            Assert.IsFalse(card.Observe(11,0,true,true,false,1,true,false));
            Assert.IsTrue(card.Observe(11,0,true,true,false,2,false,false));
            Assert.IsTrue(card.Observe(11,0,true,true,false,2,true,true));
            Assert.IsFalse(card.Observe(11,23,true,true,false,3,true,true));
            Assert.IsFalse(card.Observe(11,23,true,true,false,4,true,true));
            Assert.IsFalse(card.Observe(11,23,true,true,false,5,false,false),"Release must not apply.");
            Assert.IsFalse(card.Observe(11,23,true,true,false,5,true,false));
            Assert.IsTrue(card.Observe(11,23,true,true,false,6,false,false));
        }

        [Test]
        public void DismissalProtectsTheUnderlyingControlsAndAnIdenticalReissue()
        {
            var card=new SteamInviteInput();
            Assert.IsFalse(card.Observe(11,23,true,false,false,1,true,false));
            card.Dismiss();
            Assert.IsFalse(card.Observe(0,0,null,false,false,2,false,false));
            Assert.IsFalse(card.Observe(0,0,null,false,false,2,true,false));
            Assert.IsTrue(card.Observe(0,0,null,false,false,3,false,false));
            Assert.IsFalse(card.Observe(11,23,true,false,false,3,true,false));
            card.Dismiss();
            Assert.IsFalse(card.Observe(11,23,true,false,false,4,true,false));
            Assert.IsTrue(card.Observe(11,23,true,false,false,5,false,false));
        }

        [Test]
        public void AnOfferMustShowItsOwnDestinationWorldAndSwitchWarning()
        {
            var card=new SteamInviteInput();
            Assert.IsFalse(card.Observe(11,23,true,false,false,1,true,false));
            Assert.IsFalse(card.Observe(12,23,true,false,false,2,true,false));
            Assert.IsFalse(card.Observe(12,23,false,false,false,3,true,false));
            Assert.IsFalse(card.Observe(12,23,false,true,false,4,true,false));
            Assert.IsFalse(card.Observe(12,23,false,true,true,5,true,false));
            Assert.IsTrue(card.Observe(12,23,false,true,true,6,false,false));
            Assert.IsFalse(card.Observe(12,23,false,true,true,9,false,false),"The last repaint was stale.");
        }

        [Test]
        public void ColdLaunchAcceptsGameOptionsButOnlyOneDestination()
        {
            Assert.That(SteamLobbyPolicy.ProcessLobby(new[]{"game","-noaudio",Flag,"12","-windowed"}),Is.EqualTo(12UL));
            foreach(var args in new[]{new[]{"game",Flag},new[]{Flag,"-1"},new[]{Flag,"12",Flag,"13"},
                new[]{Flag,"12",Flag},new[]{Flag,"12 -nsj-host"},new[]{Flag,"18446744073709551616"}})
                Assert.That(SteamLobbyPolicy.ProcessLobby(args),Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PreviewAwaitsSpecificLobbyThenRequiresTheSameWorldOnAcceptance(bool tokyo)
        {
            var preview=new SteamInvitePreview();
            int reads=0;
            bool? Lookup(ulong id)
            {
                reads++;
                Assert.That(id,Is.EqualTo(17UL));
                return SteamLobbyPolicy.InviteMode(SteamLobbyPolicy.Tag,"build","build",SteamLobbyPolicy.Mode(tokyo));
            }
            Assert.That(preview.Begin(17,0,3));
            preview.Observe(4,4,true);
            preview.Observe(17,123,true);
            Assert.That(preview.Resolve(4,Lookup,out _,out _),Is.False);
            Assert.That(reads,Is.Zero);
            preview.Observe(17,17,true);
            Assert.That(preview.Resolve(5,Lookup,out var world,out var problem));
            Assert.That(problem,Is.Null);
            Assert.That(world,Is.EqualTo(tokyo));
            Assert.That(SteamInvitePreview.Matches(world,tokyo));
            Assert.That(SteamInvitePreview.Matches(world,!tokyo),Is.False);
            Assert.That(SteamInvitePreview.Matches(world,null),Is.False);
            Assert.That(SteamInvitePreview.Matches(null,null),Is.False);
            Assert.That(preview.Resolve(6,Lookup,out _,out _),Is.False);
            Assert.That(reads,Is.EqualTo(1));
        }

        [TestCase("","build","tokyo-1980")]
        [TestCase("other","build","shiosai")]
        [TestCase(SteamLobbyPolicy.Tag,"playtest-build","shiosai")]
        [TestCase(SteamLobbyPolicy.Tag,"build","other")]
        public void SuccessfulCallbackWithoutCompatibleMetadataCannotOfferARide(string game,string build,string mode)
        {
            var preview=new SteamInvitePreview();
            Assert.That(preview.Begin(11,0,0));
            preview.Observe(11,11,true);
            Assert.That(preview.Resolve(1,_=>SteamLobbyPolicy.InviteMode(game,build,"build",mode),
                out var world,out var problem));
            Assert.That(world,Is.Null);
            Assert.That(problem,Is.EqualTo("incompatible"));
        }

        [Test]
        public void FailureCancellationAndTimeoutNeverUseCachedData()
        {
            var preview=new SteamInvitePreview();
            bool? Lookup(ulong id){Assert.Fail("Unexpected cache read");return true;}
            Assert.That(preview.Begin(11,0,0));
            preview.Observe(11,0,false);
            Assert.That(preview.Resolve(.1,Lookup,out var world,out var problem));
            Assert.That(world,Is.Null);
            Assert.That(problem,Is.EqualTo("rideClosed"));
            Assert.That(preview.Begin(12,0,.2),Is.False);
            Assert.That(preview.Begin(12,0,2));
            preview.Clear();
            preview.Observe(12,12,true);
            Assert.That(preview.Resolve(3,Lookup,out _,out _),Is.False);
            Assert.That(preview.Begin(13,72,4));
            preview.Observe(13,13,true);
            Assert.That(preview.Resolve(14,Lookup,out world,out problem));
            Assert.That(world,Is.Null);
            Assert.That(problem,Is.EqualTo("timeout"));
            Assert.That(preview.Pending,Is.False);
            Assert.That(preview.Sender,Is.Zero);
        }

        [Test]
        public void BlockedOverlayCancelsTheMatchingAnonymousPreviewEvenAfterSteamReplied()
        {
            var preview=new SteamInvitePreview();
            Assert.IsTrue(preview.Begin(41,0,1));
            preview.Observe(41,41,true);
            preview.Ignore(41,73,4);
            Assert.IsFalse(preview.Pending);
            preview.Observe(41,41,true);
            Assert.IsFalse(preview.Resolve(4.1,_=>throw new AssertionException("Read a cancelled offer"),
                out _,out _));
            Assert.IsNull(preview.Notice(4.1));
            Assert.IsFalse(preview.Begin(41,0,4.2));
            Assert.IsTrue(preview.Begin(41,74,4.3),"Another known inviter can still offer that room.");
            preview.Ignore(41,73,4.4);
            Assert.AreEqual(74UL,preview.Sender);
            Assert.AreEqual(41UL,preview.Target);
        }

        [Test]
        public void BlockBeforeLaunchSuppressesOnlyTheImmediateEchoOfThatLobby()
        {
            var preview=new SteamInvitePreview();
            preview.Ignore(41,73,1);
            Assert.IsFalse(preview.Begin(41,0,1));
            Assert.IsFalse(preview.Begin(41,0,2.99));
            Assert.IsTrue(preview.Begin(41,0,3),"A senderless link cannot identify a friend forever.");
            preview.Clear();
            preview.Ignore(41,73,5);
            Assert.IsTrue(preview.Begin(42,0,5));
            preview.Ignore(41,73,5.1);
            Assert.AreEqual(42UL,preview.Target);
            preview.Observe(42,42,true);
            Assert.IsTrue(preview.Resolve(6,_=>false,out var world,out var problem));
            Assert.AreEqual(false,world);
            Assert.IsNull(problem);
        }

        [Test]
        public void InterleavedBlockedInvitationsCannotReappearAsAnonymousOffers()
        {
            var preview=new SteamInvitePreview();
            preview.Ignore(41,73,1);
            preview.Ignore(42,74,1.5);
            Assert.IsFalse(preview.Begin(41,0,1.6),"The second room must not displace the first.");
            Assert.IsFalse(preview.Begin(42,0,1.7));
            Assert.IsFalse(preview.Pending);
            Assert.IsTrue(preview.Begin(41,75,1.8),"A different identified friend can invite to the same room.");
            preview.Clear();
            Assert.IsFalse(preview.Begin(42,0,3),"Dismissing another offer does not free this room.");
            Assert.IsTrue(preview.Begin(41,0,3),"The first room expires on its own schedule.");
        }

        [Test]
        public void RepeatedCallbacksRefreshOneRoomWithoutDelayingOtherLaunches()
        {
            var preview=new SteamInvitePreview();
            preview.Ignore(41,73,1);
            preview.Ignore(42,73,1.5);
            for(int i=0;i<64;i++)preview.Ignore(41,73,2);
            Assert.IsFalse(preview.Begin(41,0,3.5));
            Assert.IsTrue(preview.Begin(42,0,3.5),"Only room 41 was refreshed.");
        }

        [Test]
        public void OverflowProtectsDisplacedRoomsWithoutLockingOutFriendsOrExtendingTheWindow()
        {
            var preview=new SteamInvitePreview();
            for(ulong lobby=1;lobby<=40;lobby++)preview.Ignore(lobby,73,1);
            Assert.IsFalse(preview.Begin(1,0,1.1));
            Assert.IsFalse(preview.Begin(40,0,1.2));
            Assert.IsTrue(preview.Begin(1,74,1.3));
            preview.Clear();
            preview.Ignore(41,73,1.5);
            Assert.IsFalse(preview.Begin(1,0,2.99));
            Assert.IsFalse(preview.Begin(41,0,3),"Newer blocked rooms still have their own deadline.");
            Assert.IsTrue(preview.Begin(1,0,3));
        }

        [Test]
        public void ANewBlockInvalidatesAnIdentifiedPreviewBeforeTheNextClick()
        {
            var preview=new SteamInvitePreview();
            Assert.IsTrue(preview.Begin(41,73,0));
            preview.Ignore(41,73,1);
            preview.Observe(41,41,true);
            Assert.IsFalse(preview.Resolve(2,_=>true,out _,out _));
            Assert.Zero(preview.Target);
            Assert.Zero(preview.Sender);
            Assert.IsNull(preview.Notice(2));
        }

        [Test]
        public void OnlyAnonymousInvitationsForTheSameRoomCanGainALateOverlaySender()
        {
            var preview=new SteamInvitePreview();
            Assert.IsTrue(preview.Begin(41,0,0));
            ulong card=preview.Target,sender=preview.Sender;
            preview.Observe(41,41,true);
            Assert.IsTrue(preview.Resolve(1,_=>true,out var world,out var problem));
            Assert.AreEqual(true,world);
            Assert.IsNull(problem);
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(card,sender,42,73));
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(card,sender,41,0));
            Assert.IsTrue(SteamInvitePreview.SuppliesSender(card,sender,41,73));
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(card,73,41,74),"First identified sender stays bound.");
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(card,null,41,73),"Public admissions have no inviter.");
            Assert.IsFalse(SteamInvitePreview.SuppliesSender(0,0,0,73));
        }

        [Test]
        public void FullInvitationCannotBeReopenedAsAnUnboundLaunchWhileRetryIsVisible()
        {
            var retry=new RideRetry();
            var preview=new SteamInvitePreview();
            retry.Offer(41,true,false,10,73);
            Assert.IsFalse(preview.Begin(41,0,12,retry));
            Assert.IsFalse(preview.Pending,"No second lobby metadata request.");
            Assert.IsFalse(preview.Begin(41,73,13,retry));
            Assert.IsTrue(preview.Begin(41,74,14,retry),"A different friend may invite to this lobby.");
            Assert.AreEqual(74UL,preview.Sender);
            Assert.IsFalse(retry.TryRestoreInvitation(15,user=>user==73,out _));
            Assert.AreEqual(74UL,preview.Sender);
            Assert.IsTrue(preview.Pending);
        }

        [Test]
        public void LateNamedOverlayIdentifiesAnAnonymousRefusalWithoutExtendingIt()
        {
            var retry=new RideRetry();
            var preview=new SteamInvitePreview();
            retry.Offer(41,true,false,10);
            retry.Identify(41,73); // OfferInvitation binds the sender before preview.
            Assert.IsFalse(preview.Begin(41,73,98,retry));
            Assert.IsFalse(preview.Begin(41,0,99,retry));
            Assert.IsTrue(retry.TryRestoreInvitation(99,_=>false,out var sender));
            Assert.AreEqual(73UL,sender);
            Assert.IsTrue(preview.Begin(41,0,100,retry),"A fresh launch at expiry is eligible.");
            Assert.IsFalse(retry.Available(100));
        }

        [Test]
        public void ARefusedPublicSearchAndAnUnrelatedRoomDoNotConsumeInvitations()
        {
            var retry=new RideRetry();
            var preview=new SteamInvitePreview();
            retry.Offer(41,false,false,10);
            Assert.IsTrue(preview.Begin(41,0,12,retry));
            preview.Clear();
            retry.Offer(41,true,false,13,73);
            Assert.IsTrue(preview.Begin(42,0,14,retry));
        }

        [TestCase("accept")]
        [TestCase("joining")]
        [TestCase("entered")]
        [TestCase("full")]
        [TestCase("waiting")]
        [TestCase("connecting")]
        public void ABlockDuringAdmissionPreventsAnAnonymousEcho(string stage)
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Blocked during invitation");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            FieldInfo Field(string name)=>typeof(Journey).GetField(name,flags);
            void Set(string name,object value)=>Field(name).SetValue(game,value);
            void Call(string name,params object[] args)=>typeof(Journey).GetMethod(name,flags).Invoke(game,args);
            try
            {
                typeof(Journey).GetProperty("Silent").SetValue(game,true);
                var flow=(SteamLobbyFlow)Field("room").GetValue(game);
                var preview=(SteamInvitePreview)Field("invitePreview").GetValue(game);
                var retry=(RideRetry)Field("retryRide").GetValue(game);
                var target=new CSteamID(41);
                double now=Time.unscaledTimeAsDouble;
                ((List<ulong>)Field("blockedUsers").GetValue(game)).Add(73);
                if(stage=="accept")
                {
                    Set("invited",target);
                    Set("inviter",new CSteamID(73));
                    Set("invitationUntil",now+90);
                    Call("AnswerInvite",true);
                }
                else
                {
                    flow.Enter(stage=="waiting"?SteamLobbyFlow.Stage.WaitingOwner:
                        stage=="connecting"?SteamLobbyFlow.Stage.Connecting:SteamLobbyFlow.Stage.Joining,now);
                    Set(stage is "waiting" or "connecting"?"lobby":"joining",target);
                    Set("invitedBy",73UL);
                    if(stage is "entered" or "full")
                    {
                        var response=stage=="full"?EChatRoomEnterResponse.k_EChatRoomEnterResponseFull:
                            EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess;
                        Call("Joined",new LobbyEnter_t{m_ulSteamIDLobby=41,m_EChatRoomEnterResponse=(uint)response},false,true);
                    }
                    else Call("TickNetwork");
                    Assert.AreEqual("unavailable",Field("status").GetValue(game));
                }
                Assert.AreEqual(SteamLobbyFlow.Stage.Idle,flow.State);
                Assert.IsFalse(retry.Available(now));
                Assert.AreEqual(CSteamID.Nil,Field("lobby").GetValue(game));
                Assert.AreEqual(CSteamID.Nil,Field("joining").GetValue(game));
                Assert.AreEqual(CSteamID.Nil,Field("invited").GetValue(game));
                Assert.IsNull(Field("invitedBy").GetValue(game));
                now=Time.unscaledTimeAsDouble;
                Assert.IsFalse(preview.Begin(41,0,now+1));
                Assert.IsTrue(preview.Begin(41,74,now+1));
                preview.Clear();
                Assert.IsTrue(preview.Begin(41,0,now+2));
            }
            finally {Object.DestroyImmediate(root);}
        }

        [Test]
        public void BlockingTheInviterWhileFullRevokesTheRetryAndOnlyItsAnonymousEcho()
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var root=new GameObject("Blocked full-room retry");
            root.SetActive(false);
            var game=root.AddComponent<Journey>();
            FieldInfo Field(string name)=>typeof(Journey).GetField(name,flags);
            try
            {
                var retry=(RideRetry)Field("retryRide").GetValue(game);
                var preview=(SteamInvitePreview)Field("invitePreview").GetValue(game);
                double now=Time.unscaledTimeAsDouble;
                retry.Offer(41,true,false,now,73);
                Field("status").SetValue(game,"roomFull");
                ((List<ulong>)Field("blockedUsers").GetValue(game)).Add(73);
                // Steam stays off. The stored account block is sufficient.
                typeof(Journey).GetMethod("TickNetwork",flags).Invoke(game,null);
                now=Time.unscaledTimeAsDouble;
                Assert.AreEqual("unavailable",Field("status").GetValue(game));
                Assert.IsFalse(retry.Available(now));
                Assert.IsFalse(preview.Begin(41,0,now+1));
                Assert.IsTrue(preview.Begin(41,74,now+1));
                preview.Clear();
                Assert.IsTrue(preview.Begin(41,0,now+2));
            }
            finally {Object.DestroyImmediate(root);}
        }

        [Test]
        public void RefusalRetainsALateSenderWithoutExtendingTheRetry()
        {
            var retry=new RideRetry();
            retry.Offer(41,true,false,10);
            retry.Identify(42,73);
            retry.Identify(41,0);
            Assert.IsTrue(retry.TryRestoreInvitation(11,_=>true,out ulong sender));
            Assert.Zero(sender);
            retry.Identify(41,73);
            retry.Identify(41,74);
            Assert.IsTrue(retry.TryRestoreInvitation(99,_=>false,out sender));
            Assert.AreEqual(73UL,sender);
            Assert.IsFalse(retry.Available(100));
            retry.Offer(41,true,false,101);
            retry.Identify(41,73);
            Assert.IsFalse(retry.TryRestoreInvitation(102,user=>user==73,out _));
            Assert.IsFalse(retry.Available(102),"The offer cannot come back on unblock.");
            retry.Offer(41,false,false,103);
            retry.Identify(41,73);
            Assert.IsFalse(retry.Invited);
            Assert.IsTrue(retry.Available(104));
        }

        [Test]
        public void OverlayHasPriorityWithoutOverlappingReadsOrLosingSender()
        {
            var preview=new SteamInvitePreview();
            Assert.That(preview.Begin(11,0,0));
            Assert.That(preview.Begin(12,0,.1),Is.False);
            Assert.That(preview.Begin(13,75,.2));
            preview.Observe(11,11,true);
            Assert.That(preview.Resolve(.3,_=>true,out _,out _),Is.False);
            Assert.That(preview.Target,Is.EqualTo(13UL));
            Assert.That(preview.Sender,Is.EqualTo(75UL));
            Assert.That(preview.Begin(14,0,3),Is.False);
            preview.Clear();
            Assert.That(preview.Begin(15,0,4));
            Assert.That(preview.Begin(15,81,4.1),Is.False);
            Assert.That(preview.Target,Is.EqualTo(15UL));
            Assert.That(preview.Sender,Is.EqualTo(81UL));
        }
    }
}
