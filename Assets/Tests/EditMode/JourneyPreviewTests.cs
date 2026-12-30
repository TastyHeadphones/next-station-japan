using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Shiosai.Tests
{
    public sealed class JourneyPreviewTests
    {
        // Read the shipped table without changing the player's language preference.
        static string[] Translations(string key)
        {
            var rows=Resources.Load<TextAsset>("Passenger").text.Split('\n');
            var fields=rows.Single(row=>row.StartsWith(key+"|",StringComparison.Ordinal)).TrimEnd().Split('|');
            Assert.That(fields.Length,Is.EqualTo(Words.Codes.Length+1),key);
            return fields.Skip(1).ToArray();
        }

        static void Claims(string key,params int[] values)
        {
            foreach(var translation in Translations(key))
                foreach(int count in values)
                    Assert.That(Regex.IsMatch(translation,@"(?<!\d)"+count.ToString(CultureInfo.InvariantCulture)+@"(?!\d)"),
                        Is.True,key+" — "+translation);
        }

        [Test]
        public void EditionCountsMatchTheSelectableNetworkAndJournal()
        {
            var demo=new TokyoNetwork(true);
            var full=new TokyoNetwork(false);
            int tickets=new TravelJournal(full).Tickets.Length;
            int free=new TravelJournal(demo).Tickets.Length;
            Claims("journeySample",demo.Lines.Count,free);
            Claims("journeyNetwork",full.Lines.Count(l=>!l.National),full.Lines.Count(l=>l.National));
            Claims("journeyRoutes",full.Lines.Count);
            Claims("journeyTickets",tickets,free);
            Claims("journeyScope",tickets,free,full.Lines.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FirstTripUsesTheUnstampedBookAndLeavesThePrivateSamplesAlone(bool demo)
        {
            var journal=new TravelJournal(new TokyoNetwork(demo));
            journal.Merge("M,@O,@P");
            var before=journal.Export();
            var trip=Journey.FirstTripCard(journal,SampleTrip.Mode.Standard);
            Assert.AreSame(journal.Tickets[0],trip);
            Assert.AreEqual(1,trip.Ordinal);
            Assert.AreEqual("日本橋",trip.First.Stops[trip.Origin].Name);
            Assert.AreEqual("大手町",trip.First.Stops[trip.FirstHub].Name);
            Assert.AreEqual("東京",trip.Second.Stops[trip.Destination].Name);
            Assert.IsNull(Journey.FirstTripCard(journal,SampleTrip.Mode.Alone));
            Assert.IsNull(Journey.FirstTripCard(journal,SampleTrip.Mode.Together));
            Assert.AreEqual(before,journal.Export());
            journal.Merge("@T"+journal.Tickets[1].Id);
            Assert.IsNull(Journey.FirstTripCard(journal,SampleTrip.Mode.Standard),
                "Any transfer stamp, including an imported one, retires this suggestion.");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TitleOffersAnUnearnedTripWithinThisEditionUntilTheBookIsComplete(bool demo)
        {
            var book=new TravelJournal(new TokyoNetwork(demo));
            int[] order=demo?new[]{1,2,3,4,5,6,7,8}:new[]{1,13,9,11,15,2,3,4,5,6,7,8,10,12,14,16};
            foreach(int number in order)
            {
                var before=book.Export();
                var card=Journey.TitleTripCard(book,SampleTrip.Mode.Standard);
                Assert.AreSame(book.Tickets[number-1],card);
                Assert.IsFalse(book.HasStamp(card));
                Assert.IsNull(Journey.TitleTripCard(book,SampleTrip.Mode.Alone));
                Assert.IsNull(Journey.TitleTripCard(book,SampleTrip.Mode.Together));
                Assert.AreEqual(before,book.Export(),"Reading a suggestion cannot issue a stamp.");
                book.Merge("@T"+card.Id);
            }
            Assert.IsNull(Journey.TitleTripCard(book,SampleTrip.Mode.Standard));
        }

        [Test]
        public void TitleUsesOnlyAcceptedStampsAndRecognizesEitherDirectionAtAVisitedHub()
        {
            var book=new TravelJournal(new TokyoNetwork(false));
            book.Merge("M,@P,@O");
            var offer=DemoStampPlan.Preview(book,0,i=>i==0?"@Tnihombashi-tokyo,@Ttokyo-hibiya":"",0);
            var chosen=offer.Selected(book,1);
            Assert.AreEqual(1,Journey.TitleTripCard(book,SampleTrip.Mode.Standard).Ordinal);
            book.Merge(chosen.Source);
            var next=Journey.TitleTripCard(book,SampleTrip.Mode.Standard);
            Assert.AreEqual(13,next.Ordinal);
            Assert.AreEqual("東京",next.First.Stops[next.FirstHub].Name);
            Assert.AreEqual("新橋",next.Second.Stops[next.Destination].Name);
            // Complete a different direction than the suggested one at each hub.
            foreach(var (taken,expected) in new[]{(14,9),(10,11),(12,15),(16,2)})
            {
                book.Merge("@T"+book.Tickets[taken-1].Id);
                Assert.AreEqual(expected,Journey.TitleTripCard(book,SampleTrip.Mode.Standard).Ordinal);
            }
        }

        [Test]
        public void TitleCallsOutOnlyNewTransfersAndExplainsTheChangeOfOrigin()
        {
            var book=new TravelJournal(new TokyoNetwork(false));
            var first=book.Tickets[0];
            var tokyo=book.Tickets[12];
            Assert.IsFalse(Journey.NewInterchange(book,first));
            Assert.AreEqual("ticketOrder",Journey.TicketOrderKey(book,tokyo));
            Assert.AreEqual("東京",first.Second.Stops[first.Destination].Name);
            Assert.AreEqual("大手町",tokyo.First.Stops[tokyo.Origin].Name);
            Assert.AreEqual("東京",tokyo.First.Stops[tokyo.FirstHub].Name);
            book.Merge("@T"+first.Id);
            Assert.IsFalse(Journey.NewInterchange(book,book.Tickets[1]));
            Assert.IsTrue(Journey.NewInterchange(book,tokyo));
            Assert.AreEqual("ticketTokyoReturn",Journey.TicketOrderKey(book,tokyo));
            Assert.AreEqual("ticketOrder",Journey.TicketOrderKey(book,book.Tickets[1]));
            foreach(string text in Translations("ticketTokyoReturn"))
            {
                StringAssert.Contains("01",text);
                StringAssert.Contains("13",text);
            }
            book.Merge("@T"+book.Tickets[13].Id);
            Assert.IsFalse(Journey.NewInterchange(book,tokyo),"The reverse trip credits the same interchange.");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EveryPrintedLegSeparatesItsStopCountFromItsBoardingPlatform(bool demo)
        {
            var book=new TravelJournal(new TokyoNetwork(demo));
            var tracks=Translations("changeTrack");
            var one=Translations("ticketOneStop");
            var few=Translations("ticketFewStops");
            var many=Translations("ticketManyStops");
            var ink=new GUIStyle{font=Resources.Load<Font>("Shiosai800"),fontSize=15,wordWrap=false};
            foreach(var t in book.Tickets)
            foreach(bool onward in new[]{false,true})
            {
                int expected=onward?InterchangeTrack.Number(t.Second,t.SecondHub,t.SecondDirection):
                    InterchangeTrack.Number(t.First,t.Origin,t.FirstDirection);
                int count=onward?t.SecondStops:t.FirstStops;
                Assert.That(t.Stops,Is.InRange(2,20));
                var stops=Translations(Journey.StopCountKey(count));
                CollectionAssert.AreEqual(count==1?one:count<=4?few:many,stops);
                if(onward)Assert.Positive(expected,t.Id);
                for(int i=0;i<tracks.Length;i++)
                {
                    var leg=Journey.PrintedLeg(t,onward,tracks[i],stops[i]);
                    Assert.AreEqual(expected,leg.track,t.Id);
                    Assert.AreEqual(string.Format(stops[i],count),leg.stops,t.Id);
                    StringAssert.Contains(count.ToString(),leg.stops);
                    Assert.LessOrEqual(ink.CalcSize(new GUIContent(leg.stops)).x,116,leg.stops);
                    if(expected==0)Assert.IsNull(leg.platform,t.Id);
                    else
                    {
                        Assert.AreEqual(string.Format(tracks[i],expected),leg.platform,t.Id);
                        Assert.AreNotEqual(leg.platform,leg.stops,t.Id);
                        Assert.LessOrEqual(ink.CalcSize(new GUIContent(leg.platform)).x,83,leg.platform);
                    }
                }
            }
            Assert.IsNull(Journey.PrintedLeg(book.Tickets[0],false,tracks[0],one[0]).platform,
                "Nihombashi has no numbered departure sign in this edition.");
        }

        [Test]
        public void HibiyaTicketGivesTheGreenLineWayfindingCueAndSignedDestination()
        {
            var book=new TravelJournal(new TokyoNetwork(true));
            var t=book.Tickets[1];
            Assert.AreEqual("ticketTip",Journey.TicketTipKey(book.Tickets[0]));
            Assert.AreEqual("ticketGreenTip",Journey.TicketTipKey(t));
            var start=Journey.PrintedLeg(t,false,"Track {0}","{0} stop");
            var change=Journey.PrintedLeg(t,true,"Track {0}","{0} stops");
            Assert.AreEqual("Track 2",start.platform);
            Assert.AreEqual("1 stop",start.stops);
            Assert.AreEqual("Track 5",change.platform);
            Assert.AreEqual("2 stops",change.stops);
            var end=t.Second.Stops[t.SecondDirection>0?t.Second.Count-1:0];
            Assert.AreEqual("Yoyogi-uehara",end.Roman);
            var tips=Translations(Journey.TicketTipKey(t));
            var style=new GUIStyle{font=Resources.Load<Font>("Shiosai550"),fontSize=17,wordWrap=false};
            for(int i=0;i<tips.Length;i++)
            {
                string direction=i==1 || i==7?end.Name:end.Roman;
                string text=string.Format(tips[i],change.track,direction);
                StringAssert.Contains("5",text);
                StringAssert.Contains(direction,text);
                Assert.LessOrEqual(style.CalcSize(new GUIContent(text)).x,1054,text);
            }
        }

        [Test]
        public void ReturningTitleUsesActualTracksAndTheGuideForTheSameDirection()
        {
            var book=new TravelJournal(new TokyoNetwork(false));
            var guide=Enumerable.Range(0,5).SelectMany(i=>new[]{Journey.TransferExample(i),Journey.TransferExample(i,true)})
                .ToDictionary(row=>row.number,row=>row.tip+"Walk");
            var regular=Resources.Load<Font>("Shiosai550");
            var bold=Resources.Load<Font>("Shiosai800");
            var body=new GUIStyle{font=regular,fontSize=16,wordWrap=true};
            var route=new GUIStyle{font=bold,fontSize=14,wordWrap=false};
            foreach(var t in book.Tickets)
            {
                Assert.Positive(InterchangeTrack.Number(t.First,t.FirstHub,t.FirstDirection),t.Id);
                Assert.Positive(InterchangeTrack.Number(t.Second,t.SecondHub,t.SecondDirection),t.Id);
                foreach(var line in new[]{t.First,t.Second})
                    foreach(var name in new[]{line.Name,line.Roman})
                        Assert.LessOrEqual(route.CalcSize(new GUIContent(name)).x,172,name);
                string key=Journey.TitleTripCue(t.Ordinal);
                Assert.AreEqual(guide.TryGetValue(t.Ordinal,out var cue)?cue:"ticketFinish",key,t.Id);
                var destination=t.Second.Stops[t.Destination];
                var words=Translations(key);
                for(int i=0;i<words.Length;i++)
                {
                    string text=words[i];
                    if(key=="ticketFinish")text+="   ·   "+(i==1 || i==7?destination.Name:destination.Roman);
                    Assert.LessOrEqual(body.CalcHeight(new GUIContent(text),458),51,text);
                }
            }
        }

        [TestCase(1280,720)]
        [TestCase(1024,768)]
        [TestCase(2560,1080)]
        public void FirstTripCardIsReachableWithoutChangingTheDefaultStart(int width,int height)
        {
            var pad=new MenuPadCursor();
            var view=new Rect(0,0,width,height);
            float scale=Mathf.Min(width/1330f,height/820f);
            var slot=Journey.FirstTripArea(width/scale,height/scale);
            var card=new Rect(slot.position*scale,slot.size*scale);
            var start=new Rect(width*.057f,height*.213f+219*scale,338*scale,52*scale);
            Assert.Greater(card.xMin,width*.057f+574*scale);
            Assert.Greater(card.yMin,51*scale);
            Assert.Less(card.yMax,height-129*scale);
            Assert.Less(card.xMax,width);
            pad.Enter(Page.Title,view,true);
            Assert.IsTrue(start.Contains(pad.Position));
            for(int i=0;i<190 && !card.Contains(pad.Position);i++)
            {
                var delta=card.center-pad.Position;
                pad.Tick(view,1f/60,new Vector2(delta.x,-delta.y).normalized,Vector2.zero,0,false,false);
            }
            pad.Tick(view,1f/60,Vector2.zero,Vector2.zero,0,true,false);
            Assert.IsFalse(pad.Select(start));
            Assert.IsTrue(pad.Select(card));
            Assert.IsFalse(pad.Select(card));
        }

        [Test]
        public void PreviewCountsServicePatternsInEveryLanguage()
        {
            // Local and rapid services can share tracks. Use the same unit on both views.
            string[] services={"services","运营路线","маршрут","servicios","serviços",
                               "Verbindungen","dessertes","系統","połączeń","운행 계통"};
            Assert.That(services.Length,Is.EqualTo(Words.Codes.Length));
            foreach(string key in new[]{"journeyScope","journeyRoutes"})
            {
                var values=Translations(key);
                for(int i=0;i<values.Length;i++)
                    Assert.That(values[i].IndexOf(services[i],StringComparison.OrdinalIgnoreCase),
                        Is.GreaterThanOrEqualTo(0),key+" "+Words.Codes[i]);
            }
        }

        [Test]
        public void JournalAndDemoUseTheSameServiceUnitForLocalAndRapid()
        {
            // Match stems so a single stamp and a count of services can use
            // different inflections. Keep physical line labels in the atlas.
            string[] service={"service","运营路线","маршрут","servicio","serviço",
                              "Verbindung","desserte","系統","połącz","운행 계통"};
            Assert.That(service.Length,Is.EqualTo(Words.Codes.Length));
            var lines=Translations("lines");
            foreach(string key in new[]{"services","demoImportServices","journalTip","newStamp","journeySample","journeyNetwork"})
            {
                var values=Translations(key);
                for(int i=0;i<values.Length;i++)
                {
                    string context=key+" "+Words.Codes[i];
                    Assert.That(values[i].IndexOf(service[i],StringComparison.OrdinalIgnoreCase),
                        Is.GreaterThanOrEqualTo(0),context);
                    if(key=="services")
                        Assert.That(values[i],Is.Not.EqualTo(lines[i]),context);
                }
            }
        }

        [Test]
        public void AccountChangeRecoveryPointsBackToTheSteamLibrary()
        {
            string[] library={"library","库","библиотек","biblioteca","biblioteca",
                              "Bibliothek","bibliothèque","ライブラリ","bibliotek","라이브러리"};
            var instructions=Translations("steamAccountChanged");
            Assert.That(library.Length,Is.EqualTo(instructions.Length));
            for(int i=0;i<instructions.Length;i++)
            {
                StringAssert.Contains("Steam",instructions[i],Words.Codes[i]);
                Assert.That(instructions[i].IndexOf(library[i],StringComparison.OrdinalIgnoreCase),
                    Is.GreaterThanOrEqualTo(0),Words.Codes[i]);
            }
        }

        [Test]
        public void StampCopyIdentifiesThisDeviceAndDisclosesCloudSync()
        {
            string[] device={"This computer","本机","ПК","este equipo","deste computador",
                             "diesem PC","cet ordinateur","このパソコン","tego komputera","이 컴퓨터"};
            string[] login={"same computer and user login","同一用户","тем же пользователем","mismo usuario",
                            "mesmo usuário","demselben Benutzerkonto","Même compte utilisateur","同じユーザー",
                            "tym samym koncie","같은 사용자"};
            string[] guest={"Offline guest","离线访客","Офлайн-гость","Invitado sin conexión","Visitante offline",
                            "Offline-Gast","Invité hors ligne","オフラインのゲスト","Gość offline","오프라인 게스트"};
            var source=Translations("demoImportShared");
            var preview=Translations("journeyStamps");
            var destination=Translations("demoImportOffline");
            var local=Translations("journeyStampLocal");
            for(int i=0;i<preview.Length;i++)
            {
                StringAssert.Contains(device[i],source[i],Words.Codes[i]);
                StringAssert.Contains(login[i],preview[i],Words.Codes[i]);
                StringAssert.Contains(guest[i],destination[i],Words.Codes[i]);
                StringAssert.DoesNotContain("Steam",destination[i],Words.Codes[i]);
                StringAssert.DoesNotContain("Steam",local[i],Words.Codes[i]);
            }
            foreach(var warning in Translations("demoImportWarn"))
                StringAssert.Contains("Steam Cloud",warning);
            foreach(string key in new[]{"demoImport","demoImportTitle","demoImportBody","demoImportAccept",
                                        "demoImportDone","demoImportFailed","demoImportProfile","demoImportOffline"})
                Assert.That(Translations(key).Any(string.IsNullOrWhiteSpace),Is.False,key);
        }

        [Test]
        public void StampSelectionHasLocalizedLabelsAndAnOfflineNoticeWithoutCloudClaims()
        {
            foreach(string key in new[]{"demoImportPaper","demoImportTip","demoImportAdded",
                                        "demoImportNone","demoImportNew"})
                Assert.That(Translations(key).Any(string.IsNullOrWhiteSpace),Is.False,key);

            var local=Translations("demoImportLocal");
            for(int i=0;i<local.Length;i++)
            {
                Assert.That(string.IsNullOrWhiteSpace(local[i]),Is.False,Words.Codes[i]);
                Assert.That(local[i].IndexOf("Steam",StringComparison.OrdinalIgnoreCase),Is.EqualTo(-1),Words.Codes[i]);
                Assert.That(local[i].IndexOf("Cloud",StringComparison.OrdinalIgnoreCase),Is.EqualTo(-1),Words.Codes[i]);
            }
        }

        [Test]
        public void StampPreviewDistinguishesTheSharedOfflineCopyFromAccountProgress()
        {
            string[] copy={"copy","复制","копирования","copiar","copiar","Kopieren","copier","コピー","skopiowania","복사"};
            string[] shared={"shares","共用","общий","comparten","compartilha","teilen","partagé","共有","wspólny","공유"};
            string[] unsynced={"never syncs","不会同步","Синхронизации нет","No se sincroniza","Não há sincronização",
                               "nicht synchronisiert","Aucune synchronisation","同期はされません","Nie jest synchronizowany","동기화되지 않습니다"};
            var title=Translations("demoImportTitle");
            var preview=Translations("journeyStampLocal");
            for(int i=0;i<Words.Codes.Length;i++)
            {
                StringAssert.Contains(copy[i],title[i],Words.Codes[i]);
                StringAssert.Contains(shared[i],preview[i],Words.Codes[i]);
                StringAssert.Contains(unsynced[i],preview[i],Words.Codes[i]);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PrintedExamplesMatchPlayableJourneysWithoutExpandingDemoAccess(bool alternate)
        {
            var full=TransferTickets.All(new TokyoNetwork(false));
            var demo=TransferTickets.All(new TokyoNetwork(true));
            string Name(TokyoStop stop)=>stop.Name+"|"+stop.Roman;
            int[] numbers=alternate?new[]{1,10,12,14,16}:new[]{2,9,11,13,15};
            for(int i=0;i<numbers.Length;i++)
            {
                var row=Journey.TransferExample(i,alternate);
                var t=full.Single(ticket=>ticket.Ordinal==numbers[i]);
                Assert.That(row.number,Is.EqualTo(t.Ordinal));
                Assert.That(row.origin,Is.EqualTo(Name(t.First.Stops[t.Origin])));
                Assert.That(row.hub,Is.EqualTo(Name(t.First.Stops[t.FirstHub])));
                Assert.That(row.hub,Is.EqualTo(Name(t.Second.Stops[t.SecondHub])));
                Assert.That(row.destination,Is.EqualTo(Name(t.Second.Stops[t.Destination])));
                Assert.That((row.first,row.second),Is.EqualTo((t.First.Code,t.Second.Code)));
                Assert.That((row.firstInk,row.secondInk),Is.EqualTo((t.First.Colour,t.Second.Colour)));
                Assert.That(Translations(row.tip).Any(string.IsNullOrWhiteSpace),Is.False);
                Assert.That(Journey.PreviewService(row.second),Is.EqualTo((t.Second.Name,t.Second.Roman)));
                Assert.That(demo.Any(ticket=>ticket.Id==t.Id),Is.EqualTo(i==0));
                Assert.That(row.number<=TransferTickets.DemoTotal,Is.EqualTo(i==0));
                Assert.That(row.hub,Is.EqualTo(Journey.TransferExample(i,!alternate).hub));
            }
            int Hubs(TransferTicket[] tickets)=>tickets.Select(t=>t.First.Stops[t.FirstHub].Name).Distinct().Count();
            Claims("journeyTransfers",Hubs(demo),Hubs(full));
            Claims("journeyWalk",Hubs(full)-Hubs(demo));
        }

        [Test]
        public void BothGuideSidesCoverEveryAdditionalTripAndUseActualTrackNumbers()
        {
            var full=TransferTickets.All(new TokyoNetwork(false));
            var added=full.Where(t=>t.Ordinal>TransferTickets.DemoTotal).Select(t=>t.Ordinal);
            var printed=Enumerable.Range(1,4).SelectMany(i=>new[]{
                Journey.TransferExample(i).number,Journey.TransferExample(i,true).number
            });
            Assert.That(printed,Is.EquivalentTo(added));
            foreach(bool alternate in new[]{false,true})
            for(int i=0;i<5;i++)
            {
                var row=Journey.TransferExample(i,alternate);
                var t=full.Single(ticket=>ticket.Ordinal==row.number);
                int from=InterchangeTrack.Number(t.First,t.FirstHub,t.FirstDirection);
                int to=InterchangeTrack.Number(t.Second,t.SecondHub,t.SecondDirection);
                if(i==2)
                {
                    foreach(string tip in Translations(row.tip))
                        StringAssert.IsMatch(from+@"\D*→\D*"+to,tip);
                }
                else if(i==0 || alternate && (i==1 || i==4))Claims(row.tip,to);
            }
        }

        [Test]
        public void PreviewPromptsFollowTheLastInputWithoutRequiringPointerMotion()
        {
            // Merely connecting a controller should not hide the five keys.
            bool pad=Journey.PreviewPadMode(false,true,false,false);
            Assert.IsFalse(pad);
            pad=Journey.PreviewPadMode(pad,true,true,false);
            Assert.IsTrue(pad,"A shoulder or face shortcut alone activates controller prompts");
            Assert.IsTrue(Journey.PreviewPadMode(pad,true,false,false),"Release keeps the prompts");
            Assert.IsFalse(Journey.PreviewPadMode(pad,true,false,true),"Keyboard or mouse takes over");
            Assert.IsFalse(Journey.PreviewPadMode(pad,true,true,true),"Mouse click wins over a held stick");
            Assert.IsFalse(Journey.PreviewPadMode(pad,false,false,false),"Disconnect restores keyboard prompts");
        }

        [Test]
        public void DirectionalTicketFocusDelaysRepeatWithoutCatchingUpAfterAStall()
        {
            var directions=new Journey.TicketDirections();
            Vector2Int Hold(float t)=>directions.Step(Vector2.down,Vector2.zero,t);
            Assert.AreEqual(Vector2Int.down,Hold(0));
            Assert.AreEqual(Vector2Int.zero,Hold(.38f));
            Assert.AreEqual(Vector2Int.down,Hold(.40f));
            Assert.AreEqual(Vector2Int.zero,Hold(.53f));
            Assert.AreEqual(Vector2Int.down,Hold(.54f));
            Assert.AreEqual(Vector2Int.down,Hold(2));
            Assert.AreEqual(Vector2Int.zero,Hold(2.01f));
            Assert.AreEqual(Vector2Int.up,directions.Step(Vector2.up,Vector2.zero,2.02f));
            directions.Step(Vector2.zero,Vector2.zero,2.03f);
            Assert.AreEqual(Vector2Int.down,Hold(2.04f),"separate taps need no repeat delay");
        }

        [Test]
        public void SmallStickDriftAndMouseTakeoverNeverMoveTheTicket()
        {
            var directions=new Journey.TicketDirections();
            Assert.AreEqual(Vector2Int.zero,directions.Step(Vector2.left*.44f,Vector2.zero,0));
            Assert.AreEqual(Vector2Int.right,directions.Step(Vector2.right,Vector2.zero,.02f));
            Assert.AreEqual(Vector2Int.zero,directions.Step(new(.65f,.7f),Vector2.zero,.06f),"diagonal wobble");
            Assert.AreEqual(Vector2Int.zero,directions.Step(Vector2.right,Vector2.zero,.5f,true));
            Assert.AreEqual(Vector2Int.zero,directions.Step(Vector2.right,Vector2.zero,3f),"no repeat after input handoff");
            directions.Step(Vector2.right*.25f,Vector2.zero,4f);
            Assert.AreEqual(Vector2Int.down,directions.Step(Vector2.right,Vector2.down,4.01f),"D-pad takes priority");
        }

        [Test]
        public void DPadTracksExactlyOneTransferOnBothSidesAndWrapsAtEachEnd()
        {
            var directions=new Journey.TicketDirections();
            int focus=0;
            int[] a={2,9,11,13,15},b={1,10,12,14,16};
            for(int i=0;i<10;i++)
            {
                Assert.AreEqual(a[i%5],Journey.TransferExample(focus).number);
                Assert.AreEqual(b[i%5],Journey.TransferExample(focus,true).number);
                Vector2Int move=directions.Step(Vector2.zero,Vector2.down,i);
                Assert.AreEqual(0,move.x,"vertical selection cannot turn the page");
                focus=Journey.AdjacentPreviewRow(focus,-move.y);
                directions.Step(Vector2.zero,Vector2.zero,i+.1f);
            }
            Assert.AreEqual(0,focus);
        }

        [Test]
        public void EnlargedArrowsBrowseOnlyTheFiveExamplesOnTheOpenSide()
        {
            foreach(bool alternate in new[]{false,true})
            {
                var order=alternate?new[]{1,10,12,14,16}:new[]{2,9,11,13,15};
                for(int i=0;i<order.Length;i++)
                    foreach(int direction in new[]{-1,1})
                    {
                        int j=Journey.AdjacentPreviewRow(i,direction);
                        var neighbor=Journey.TransferExample(j,alternate);
                        Assert.AreEqual(order[(i+direction+5)%5],neighbor.number);
                        Assert.AreEqual(i,Journey.AdjacentPreviewRow(j,-direction));
                    }
            }
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.AdjacentPreviewRow(-1,1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.AdjacentPreviewRow(5,-1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.AdjacentPreviewRow(0,0));
        }

        [Test]
        public void ShortcutAndPointerPointToTheSameRowAcrossBothSides()
        {
            int[] sideA={2,9,11,13,15},sideB={1,10,12,14,16};
            var pad=new MenuPadCursor();
            var card=new Rect(0,0,1260,760);
            pad.Enter(Page.Tickets,card,true);
            for(int i=0;i<5;i++)
            {
                var (digit,area)=Journey.PreviewRow(i);
                Assert.AreEqual(i+1,digit);
                Assert.AreEqual(sideA[i],Journey.TransferExample(digit-1).number);
                Assert.AreEqual(sideB[i],Journey.TransferExample(digit-1,true).number);
                Assert.IsTrue(area.Contains(new Vector2(32,123+106*i)),"key and magnifier");
                Assert.IsTrue(area.Contains(new Vector2(1225,123+106*i)),"ticket stub");
                Assert.IsFalse(area.Overlaps(new Rect(710,15,242,40)),"header");
                Assert.IsFalse(area.Overlaps(new Rect(993,609,246,51)),"flip");
                if(i>0)Assert.IsFalse(area.Overlaps(Journey.PreviewRow(i-1).bounds));

                // Keep the general pointer model as a geometry check. The
                // live controller now uses directional focus for these rows.
                for(int step=0;step<60 && !area.Contains(pad.Position);step++)
                {
                    var stick=area.center.y<pad.Position.y?Vector2.up:Vector2.down;
                    pad.Tick(card,1f/60,stick,Vector2.zero,0,false,false);
                }
                pad.Tick(card,1f/60,Vector2.zero,Vector2.zero,0,true,false);
                for(int row=0;row<5;row++)Assert.AreEqual(i==row,pad.Select(Journey.PreviewRow(row).bounds));
                Assert.IsFalse(pad.Select(area));
            }
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.PreviewRow(-1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.PreviewRow(5));
        }

        [Test]
        public void EnlargedTicketsIdentifyTheActualTrainsAndAnyIntermediateStop()
        {
            var full=TransferTickets.All(new TokyoNetwork(false));
            string Name(TokyoStop stop)=>stop.Name+"|"+stop.Roman;
            foreach(bool alternate in new[]{false,true})
            for(int i=0;i<5;i++)
            {
                var row=Journey.TransferExample(i,alternate);
                var t=full.Single(ticket=>ticket.Ordinal==row.number);
                var legs=Journey.PreviewLegs(row.number);
                Assert.AreEqual(1,t.FirstStops,t.Id);
                Assert.AreEqual(t.First.Metres(t.Origin,t.FirstHub),legs.firstMetres,t.Id);
                Assert.AreEqual(t.Metres,legs.firstMetres+legs.secondMetres,t.Id);
                Assert.AreEqual((t.First.Name,t.First.Roman),Journey.PreviewService(row.first),t.Id);
                Assert.AreEqual(InterchangeTrack.Number(t.First,t.FirstHub,t.FirstDirection),legs.arrival,t.Id);
                Assert.AreEqual(InterchangeTrack.Number(t.Second,t.SecondHub,t.SecondDirection),legs.departure,t.Id);
                Assert.IsFalse(t.Second.Circular,t.Id);
                Assert.AreEqual(Name(t.Second.Stops[t.SecondDirection>0?t.Second.Count-1:0]),legs.towards,t.Id);
                Assert.AreEqual(legs.via==null?1:2,t.SecondStops,t.Id);
                if(legs.via!=null)
                    Assert.AreEqual(Name(t.Second.Stops[t.SecondHub+t.SecondDirection]),legs.via,t.Id);
            }
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.PreviewLegs(3));
        }

        [Test]
        public void OverviewExplainsTheBridgeWithoutReplacingTheTicketElevenWalk()
        {
            for(int row=1;row<=4;row++)
            {
                var route=Journey.TransferExample(row);
                var key=Journey.TransferOverviewTip(row);
                if(route.number!=11)
                {
                    Assert.AreEqual(route.tip+"Walk",key);
                    continue;
                }
                Assert.AreEqual("journeyIslandChoice",key);
                Claims(key,route.number);
                var overview=Translations(key);
                var detail=Translations(route.tip+"Walk");
                for(int i=0;i<overview.Length;i++)Assert.AreNotEqual(detail[i],overview[i],Words.Codes[i]);
            }
        }

        [Test]
        public void AlbumItineraryFollowsTicketElevenAcrossTheSamePlatformToKanda()
        {
            var route=Journey.TransferExample(Journey.Journey11ExampleRow);
            var ticket=TransferTickets.All(new TokyoNetwork(false)).Single(t=>t.Ordinal==11);
            Assert.That(route.number,Is.EqualTo(ticket.Ordinal));
            Assert.AreEqual(("JB","JC"),(route.first,route.second));
            Assert.AreEqual(("水道橋|Suidōbashi","御茶ノ水|Ochanomizu","神田|Kanda"),
                            (route.origin,route.hub,route.destination));
            Assert.AreEqual((1,1),(ticket.FirstStops,ticket.SecondStops));
            Assert.AreEqual(ticket.FirstHub,ticket.First.Neighbour(ticket.Origin,ticket.FirstDirection));
            Assert.AreEqual(ticket.Destination,ticket.Second.Neighbour(ticket.SecondHub,ticket.SecondDirection));
            Assert.AreEqual(3,InterchangeTrack.Number(ticket.First,ticket.FirstHub,ticket.FirstDirection));
            Assert.AreEqual(4,InterchangeTrack.Number(ticket.Second,ticket.SecondHub,ticket.SecondDirection));
            Assert.AreEqual(KandaWalk.PlatformSide(ticket.First.Code,ticket.FirstDirection),
                            KandaWalk.PlatformSide(ticket.Second.Code,ticket.SecondDirection));
            Claims(route.tip,3,4);
            var print=Resources.Load<Texture2D>("Journey11/Crossing");
            Assert.IsNotNull(print);
            Assert.AreEqual(16*print.height,9*print.width,"The itinerary must show the complete photograph.");
        }

        [Test]
        public void EveryPreviewExplainsStampCopyExclusionsAndUsesGoldForGinza()
        {
            string[] excluded={"are not copied","不复制","не копируются","no se copian","não são copiados",
                               "nicht kopiert","ne sont pas copiés","コピーされません","nie są kopiowane","복사되지 않습니다"};
            string[] gold={"gold","金色","золотист","dorado","dourado","goldenen","doré","金色","złotego","금색"};
            var limits=Translations("journeyStampLimits");
            var upper=Translations("journeyUpperWalk");
            var enlarge=Translations("journeyEnlarge");
            var crossing=Translations("journeyLevelChange");
            for(int i=0;i<Words.Codes.Length;i++)
            {
                StringAssert.Contains(excluded[i],limits[i],Words.Codes[i]);
                StringAssert.Contains(gold[i],upper[i],Words.Codes[i]);
                Assert.IsFalse(string.IsNullOrWhiteSpace(enlarge[i]),Words.Codes[i]);
                Assert.IsFalse(string.IsNullOrWhiteSpace(crossing[i]),Words.Codes[i]);
                Assert.IsFalse(crossing[i].Any(char.IsDigit),Words.Codes[i]);
            }
        }

        [Test]
        public void IllustratedWalksMatchTheArrivalAndDepartureFloors()
        {
            var full=TransferTickets.All(new TokyoNetwork(false));
            foreach(bool alternate in new[]{false,true})
            for(int i=0;i<5;i++)
            {
                var row=Journey.TransferExample(i,alternate);
                var t=full.Single(ticket=>ticket.Ordinal==row.number);
                var arrival=new TokyoTrip(t.First,t.FirstHub,t.FirstDirection);
                var departure=new TokyoTrip(t.Second,t.SecondHub,t.SecondDirection);
                var profile=Journey.PreviewWalk(t.Ordinal);
                Assert.That(profile.start,Is.EqualTo(arrival.Transfer.Level),t.Id);
                Assert.That(profile.end,Is.EqualTo(departure.Transfer.Level),t.Id);
                Assert.That(profile.high,Is.EqualTo(1),t.Id);
                bool flat=profile.start==profile.high && profile.end==profile.high;
                Assert.That(flat,Is.EqualTo(t.Ordinal is 11 or 12 or 15),t.Id);
                if(arrival.Kanda!=null)
                    Assert.AreEqual(KandaWalk.PlatformSide(t.First.Code,t.FirstDirection),
                                    KandaWalk.PlatformSide(t.Second.Code,t.SecondDirection),t.Id);
            }
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.PreviewWalk(3));
        }

        [Test]
        public void EveryLanguageHasTenDistinctWalkCuesWithTheRightNumbers()
        {
            var keys=Enumerable.Range(0,5).SelectMany(i=>new[]{
                Journey.TransferExample(i).tip+"Walk",Journey.TransferExample(i,true).tip+"Walk"
            }).Select(Translations).ToArray();
            for(int i=0;i<Words.Codes.Length;i++)
            {
                var cues=keys.Select(row=>row[i]).ToArray();
                Assert.AreEqual(10,cues.Distinct().Count(),Words.Codes[i]);
                foreach(string text in cues)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(text),Words.Codes[i]);
                    StringAssert.DoesNotContain("Steam",text);
                }
            }
            Claims("journeyGreenWalk",1);
            Claims("journeyRedWalk",3);
            Claims("journeyWestWalk",5);
            Claims("journeyPlazaWalk",5);
            Claims("journeySouthWalk",4,1);
            Claims("journeyClimbWalk",2,1);
            var full=TransferTickets.All(new TokyoNetwork(false));
            var tokyo=full.Single(t=>t.Ordinal==13);
            Claims("journeyArcadeWalk",InterchangeTrack.Number(tokyo.Second,tokyo.SecondHub,tokyo.SecondDirection));
            var river=full.Single(t=>t.Ordinal==12);
            int localStops=Math.Abs(river.First.Index(river.Second.Stops[river.Destination].Name)-river.FirstHub);
            Assert.AreEqual(1,river.SecondStops);
            Claims("journeyRiverWalk",localStops-river.SecondStops);
        }

        [Test]
        public void GuideFlipNamesTheOtherSideWithoutAdvertisingMoreTickets()
        {
            foreach(string label in Translations("journeyFlip"))
            {
                Assert.That(Regex.Matches(label,@"\{0\}").Count,Is.EqualTo(1),label);
                foreach(string side in new[]{"A","B"})
                {
                    string caption=string.Format(label,side);
                    StringAssert.Contains(side,caption);
                    Assert.That(caption.Any(char.IsDigit),Is.False,caption);
                }
            }
        }

        [Test]
        public void ListedStampCountsMatchTheFiveEligibleGroups()
        {
            var demo=new TokyoNetwork(true);
            var target=new TravelJournal(new TokyoNetwork(false));
            string source=string.Join(",",demo.Lines.Select(line=>line.Code)
                .Concat(TransferTickets.All(demo).Select(ticket=>"@T"+ticket.Id)))+",@O,@P";
            var plan=DemoStampPlan.Preview(target,0,slot=>slot==0?source:null,7);
            int[] counts=plan.Marks.GroupBy(item=>item.Row).OrderBy(group=>group.Key)
                             .Select(group=>group.Count()).ToArray();
            Assert.That(counts,Is.EqualTo(new[]{demo.Lines.Count,TransferTickets.DemoTotal,1,1,3}));
            Claims("journeyStampKinds",counts[0],counts[1],counts[4]);
        }

        [Test]
        public void ReceiptAndNextTicketShortcutFitInAllLanguages()
        {
            var bold=Resources.Load<Font>("Shiosai800");
            var style=new GUIStyle {font=bold,wordWrap=false};
            void Fits(string label,int size,int width)
            {
                style.fontSize=size;
                Assert.That(style.CalcSize(new GUIContent(label)).x,Is.LessThanOrEqualTo(width),label);
            }
            foreach(var label in Translations("ticketStamped"))Fits(label+"   /   16",16,269);
            foreach(var label in Translations("ticketPass"))Fits(label,17,364);
            foreach(var label in Translations("ticketExplore"))Fits(label,17,236);
            foreach(var label in Translations("ticketSpace"))Fits(label,16,92);
            foreach(var label in Translations("ticketFresh"))Fits(label,17,1056);
            foreach(var label in Translations("noTimeLimit"))Fits(label,16,191);
            // Narrowest 1330-unit canvas, with the larger controller badge.
            foreach(var label in Translations("ticketAnother"))Fits(label,15,138);
            Fits("D-pad ↑",16,72);
            Fits("16 / 16",16,80);
            foreach(var ticket in TransferTickets.All(new TokyoNetwork(false)))
            {
                var stop=ticket.Second.Stops[ticket.Destination];
                Fits(stop.Name+"   "+stop.Roman,21,364);
                Fits("16  "+stop.Name,15,160);
                Fits("16  "+stop.Roman,15,160);
                // The optional unaccompanied ride is always labelled with
                // its actual terminus, including after reversing the platform.
                var line=ticket.Second;
                foreach(var end in new[]{line.Stops[0],line.Stops[line.Count-1]})
                {
                    Fits(line.Code+"   →   "+end.Roman,15,236);
                    Fits(line.Code+"   →   "+end.Name,15,236);
                }
            }
        }

        [Test]
        public void PlatformLeafletLabelsFitAndIdentifyAPreviewOnly()
        {
            var bold=Resources.Load<Font>("Shiosai800");
            var regular=Resources.Load<Font>("Shiosai550");
            void Fits(string key,Font font,int size,int width)
            {
                var style=new GUIStyle{font=font,fontSize=size,wordWrap=false};
                foreach(var label in Translations(key))
                {
                    Assert.That(string.IsNullOrWhiteSpace(label),Is.False,key);
                    StringAssert.DoesNotContain("Steam",label,key);
                    Assert.That(style.CalcSize(new GUIContent(label)).x,Is.LessThanOrEqualTo(width),label);
                }
            }
            Fits("journeyPreview",bold,16,316);
            Fits("journeyArrival",regular,15,316);
            Fits("journeyTransfers",bold,22,894);
            Fits("journeyWalk",bold,17,894);
            Fits("journeyWalk",regular,18,894);
            Fits("journeyThrough",regular,17,905);
            var station=new GUIStyle{font=bold,fontSize=18,wordWrap=false};
            for(int i=1;i<=4;i++)
            {
                var t=Journey.TransferExample(i);
                Fits(t.tip+"Walk",regular,17,582);
                foreach(string name in t.hub.Split('|'))
                    Assert.That(station.CalcSize(new GUIContent(name)).x,Is.LessThanOrEqualTo(181),name);
            }
            Fits("journeyDetails",bold,28,382);
            Fits("place",bold,19,109);
            Fits("pairView",bold,18,200);
            Fits("pairReturn",bold,19,Journey.PreviewBackTarget(true,false).width-78);
            Fits("journeyExample",bold,19,332);
            var example=Journey.TransferExample(Journey.Journey11ExampleRow);
            Assert.That(example.number,Is.GreaterThan(TransferTickets.DemoTotal));
            Claims("journeyExample",example.number);
        }

        [Test]
        public void OnlyThePlatformLeafletSaysThatBackReturnsToTheGame()
        {
            var ride=Journey.PreviewBackTarget(true,false);
            Assert.AreEqual("pairReturn",ride.key);
            Assert.AreEqual(18,344-ride.width,"Keep the separate P/Y ticket 11 button clear");
            foreach(bool arrival in new[]{true,false})
            {
                var example=Journey.PreviewBackTarget(arrival,true);
                Assert.AreEqual("journeyPreviewBack",example.key);
                Assert.AreEqual(18,344-example.width,"Keep the enlarged ticket arrows clear");
            }
            var album=Journey.PreviewBackTarget(false,false);
            Assert.AreEqual("back",album.key);
            Assert.AreEqual(18,246-album.width,"Keep the album Details button clear");
            var returns=Translations(ride.key);
            var preview=Translations("journeyPreviewBack");
            for(int i=0;i<returns.Length;i++)Assert.AreNotEqual(preview[i],returns[i],Words.Codes[i]);
        }

        [Test]
        public void ArrivalLegendUsesActualTicketSerialsDistinctFromTheFourRowKeys()
        {
            var font=Resources.Load<Font>("Shiosai800");
            var style=new GUIStyle{font=font,fontSize=18,wordWrap=false};
            int row=0;
            foreach(int number in new[]{9,11,13,15})
            {
                row=Journey.ArrivalRowFocus(row,1);
                int shown=Journey.TransferExample(row).number;
                Assert.AreEqual(number,shown);
                string plate="No. "+shown.ToString("00",CultureInfo.InvariantCulture);
                Assert.LessOrEqual(style.CalcSize(new GUIContent(plate)).x,76,plate);
            }
            foreach(char c in "↑↓1–4")Assert.IsTrue(font.HasCharacter(c),c.ToString());
        }

        [Test]
        public void ArrivalLeafletTargetsOpenOnlyPrintedExamplesOfTheFourExtraInterchanges()
        {
            string[] stations={"新宿|Shinjuku","御茶ノ水|Ochanomizu","東京|Tokyo","赤坂見附|Akasaka-mitsuke"};
            var demo=TransferTickets.All(new TokyoNetwork(true)).Select(t=>t.Ordinal).ToArray();
            for(int digit=1;digit<=4;digit++)
            {
                var area=Journey.ArrivalRow(digit);
                var printed=Journey.TransferExample(digit);
                Assert.AreEqual(stations[digit-1],printed.hub);
                Assert.AreEqual(7+2*digit,printed.number);
                CollectionAssert.DoesNotContain(demo,printed.number);
                Assert.That(printed.number,Is.LessThanOrEqualTo(TransferTickets.Total),"existing stamp");
                foreach(int x in new[]{45,82,180,320,940})
                    Assert.IsTrue(area.Contains(new Vector2(x,area.center.y)),"key, stamp, station, walk and cue");
                Assert.That(area.yMin,Is.GreaterThan(429),"walking overview");
                Assert.That(area.yMax,Is.LessThan(626),"through-service note");
                Assert.That(area.xMax,Is.LessThan(974),"stamp-copy stub");
                if(digit>1)Assert.IsFalse(area.Overlaps(Journey.ArrivalRow(digit-1)));
            }
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.ArrivalRow(0));
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.ArrivalRow(5));
        }

        [Test]
        public void ArrivalFocusCanStartAtEitherEndAndWrapWithoutEnteringTheDemoRow()
        {
            foreach(int direction in new[]{-1,1})
            {
                int focus=0;
                for(int i=0;i<8;i++)
                {
                    focus=Journey.ArrivalRowFocus(focus,direction);
                    Assert.AreEqual(direction>0?1+i%4:4-i%4,focus);
                }
            }
            Assert.AreEqual(13,Journey.TransferExample(
                Journey.ArrivalRowFocus(Journey.ArrivalRowFocus(0,-1),-1)).number);
            Assert.AreEqual(11,Journey.TransferExample(Journey.Journey11ExampleRow).number);
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.ArrivalRowFocus(5,-1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>Journey.ArrivalRowFocus(0,0));
        }

        [Test]
        public void LeafletIllustratesOneWalkPerAdditionalInterchangeOnly()
        {
            string Hub(TransferTicket t)=>t.First.Stops[t.FirstHub].Name;
            var demo=TransferTickets.All(new TokyoNetwork(true)).Select(Hub);
            var extra=TransferTickets.All(new TokyoNetwork(false)).Select(Hub).Except(demo).ToArray();
            Claims("journeyArrival",extra.Length);
            var illustrated=Enumerable.Range(1,4).Select(i=>Journey.TransferExample(i).hub.Split('|')[0]);
            Assert.That(illustrated,Is.EquivalentTo(extra));
        }

        [Test]
        public void ArrivalExplainsOfflineTicketsAndLocalStampCopyInAllLanguages()
        {
            string[] offline={"offline","离线","без сети","sin conexión","offline","offline","hors ligne",
                              "オフライン","offline","오프라인"};
            string[] shared={"shared","共用","общий","comparte","compartilhado","gemeinsame","partagé",
                             "共有","Wspólny","공유"};
            var tickets=Translations("journeyTickets");
            var login=Translations("journeyStampLogin");
            for(int i=0;i<Words.Codes.Length;i++)
            {
                StringAssert.Contains(offline[i],tickets[i],Words.Codes[i]);
                StringAssert.Contains(shared[i],login[i],Words.Codes[i]);
                StringAssert.DoesNotContain("Steam",login[i],Words.Codes[i]);
            }
        }

        [Test]
        public void ArrivalStampParagraphsFitTheSmallestWindowAndFullSize()
        {
            var font=Resources.Load<Font>("Shiosai550");
            var style=new GUIStyle{font=font,wordWrap=true,alignment=TextAnchor.MiddleCenter};
            // Match the ride HUD scale and the ten-pixel floor in Explanation.
            foreach(float scale in new[]{450f/820,800f/1330,1f,1080f/820})
            foreach(var block in new[]{("journeyStampPick",88),("journeyStampLogin",139),("journeyStampLimits",139)})
            foreach(string text in Translations(block.Item1))
            {
                Assert.That(string.IsNullOrWhiteSpace(text),Is.False,block.Item1);
                var content=new GUIContent(text);
                float height=scale*block.Item2;
                style.fontSize=Mathf.Max(10,Mathf.RoundToInt(scale*16));
                Assert.That(style.CalcHeight(content,256*scale),Is.LessThanOrEqualTo(height),text);
            }
        }

        [Test]
        public void PreviewAndCopyLabelsFitWithoutTinyType()
        {
            // The UI can shrink individual labels to fit. Check a minimum
            // legible width against the shipped faces, including the longest translation.
            var regular=Resources.Load<Font>("Shiosai550");
            var bold=Resources.Load<Font>("Shiosai800");
            void Fits(string key,Font font,int size,float width,string argument=null)
            {
                var style=new GUIStyle{font=font,fontSize=size,wordWrap=false};
                var strings=Translations(key);
                for(int i=0;i<strings.Length;i++)
                {
                    string caption=argument==null?strings[i]:string.Format(strings[i],argument);
                    Assert.That(style.CalcSize(new GUIContent(caption)).x,Is.LessThanOrEqualTo(width),
                        key+" "+Words.Codes[i]);
                }
            }
            foreach(string key in new[]{"journeyCoast","journeyStamps","journeyStampKinds",
                                        "journeyStampLocal","journeyStampLimits"})
                Fits(key,regular,16,894);
            Fits("journeyTickets",regular,19,894);
            Fits("demoImport",bold,16,266);
            Fits("journeyStampHome",regular,17,258);
            Fits("journal",bold,20,264);
            Fits("journeyTransfers",bold,18,670);
            Fits("tickets",bold,16,246);
            Fits("journeyPreview",bold,16,235);
            Fits("cancel",bold,18,152);
            Fits("ticketDrop",bold,18,286);
            Fits("pairView",bold,16,171);
            Fits("start",bold,18,357);
            Fits("resume",bold,18,357);
            Fits("journeyScope",regular,16,580);
            Fits("journeyScope",regular,15,536);
            Fits("journeyPreviewBack",bold,18,248);
            Fits("back",bold,18,150);
            Fits("journeyDetails",bold,19,478);
            Fits("journeyStops",bold,21,139);
            Fits("journeyFull",bold,18,254);
            Fits("board",regular,17,205);
            Fits("local",bold,19,150);
            Fits("rapid",bold,19,150);
            Fits("journeyIslandChoice",regular,17,582);
            Fits("journeyIsland",bold,18,205);
            Fits("journeyLevelChange",regular,17,205);
            Fits("ticketFinish",regular,15,205);
            Fits("journeyFlip",bold,16,181,"A");
            Fits("journeyFlip",bold,16,181,"B");
            Fits("journeyEnlarge",bold,18,144);
            var keycap=new GUIStyle{font=bold,fontSize=22,wordWrap=false};
            var neighbor=new GUIStyle{font=bold,fontSize=19,wordWrap=false};
            for(int i=0;i<5;i++)
            {
                string key=Journey.PreviewRow(i).digit.ToString();
                Assert.LessOrEqual(keycap.CalcSize(new GUIContent(key)).x,32,key);
                foreach(bool alternate in new[]{false,true})
                {
                    var ticket=Journey.TransferExample(i,alternate);
                    foreach(string name in ticket.hub.Split('|'))
                    {
                        string title="No. "+ticket.number.ToString("00",CultureInfo.InvariantCulture)+"   ·   "+name;
                        Assert.LessOrEqual(neighbor.CalcSize(new GUIContent(title)).x,325,title);
                    }
                }
            }
            Fits("ticketFreshHub",bold,14,165);
            Fits("pairView",bold,14,142);
            Fits("ticketOrder",bold,16,1056);
            Fits("ticketTokyoReturn",bold,16,1056);
            Fits("changeTrack",bold,17,111,"5");
            Fits("ticketOnFoot",bold,18,240);
            foreach(string key in new[]{"board","ticketChangeAt","ticketFinish"})Fits(key,bold,20,281);
            for(int i=0;i<5;i++)Fits(Journey.TransferExample(i,true).tip,regular,15,239);
            foreach(bool alternate in new[]{false,true})
                for(int i=0;i<5;i++)
                {
                    string key=Journey.TransferExample(i,alternate).tip+"Walk";
                    Fits(key,regular,17,634);
                    Fits(key,regular,22,839);
                }
            Fits("demoImportTitle",bold,31,709);
            Fits("demoImportServices",bold,16,245);
            Fits("demoImportShared",bold,16,414);
            Fits("demoImportOffline",bold,16,421);
            var wrap=new GUIStyle{font=regular,fontSize=17,wordWrap=true};
            foreach(var line in Translations("ticketRoam"))
                Assert.That(wrap.CalcHeight(new GUIContent(line),120),Is.LessThanOrEqualTo(68),line);
            foreach(var line in Translations("ticketTip"))
                Assert.That(wrap.CalcHeight(new GUIContent(line),458),Is.LessThanOrEqualTo(82),line);
            foreach(var line in Translations("demoImportTip"))
                Assert.That(wrap.CalcHeight(new GUIContent(line),914),Is.LessThanOrEqualTo(59),line);
            foreach(var line in Translations("demoImportLocal"))
                Assert.That(wrap.CalcHeight(new GUIContent(line),914),Is.LessThanOrEqualTo(77),line);
        }

        [Test]
        public void TransferGuideKeepsShiosaiInBothEditionsAndMakesNoSteamPromises()
        {
            string[] coast={"Shiosai","潮彩","Сиосай","Shiosai","Shiosai","Shiosai","Shiosai","潮彩","Shiosai","시오사이"};
            var sample=Translations("journeyCoast");
            StringAssert.DoesNotContain("全29",Translations("journeyRoutes")[7]);
            StringAssert.DoesNotContain("新線",Translations("journeyWest")[0]);
            for(int i=0;i<sample.Length;i++)StringAssert.Contains(coast[i],sample[i],Words.Codes[i]);
            foreach(string key in new[]{"journeyTransfers","journeyWalk","journeyThrough","journeyBoth","journeyFull",
                                        "journeyPreviewBack","journeyTickets","journeyStamps","journeySample",
                                        "journeyCoast","journeyStampKinds","journeyStampLocal","journeyStampLimits"})
                foreach(var translation in Translations(key))
                {
                    Assert.That(string.IsNullOrWhiteSpace(translation),Is.False,key);
                    StringAssert.DoesNotContain("Steam",translation,key);
                }
        }
    }
}
