// Included only in check_demo_import.py's disposable, mixer-disabled Mac players.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Shiosai
{
    public sealed partial class Journey
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartDemoImportProbe()
        {
            const string token="__IMPORT_TRIAL__";
            var args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"-nsj-import-trial");
            if(!Guid.TryParseExact(token,"N",out _) ||
               Application.companyName!="import"+token || Application.productName!="journal"+token ||
               Application.identifier!="com.import"+token+".journal"+token ||
               at<0 || at+2>=args.Length || !Directory.Exists(args[at+1]) ||
               Array.IndexOf(args,"-nsj-window-test")<0 || Array.IndexOf(args,"-noaudio")<0 ||
               Array.IndexOf(args,"-nsj-offline")<0)
            {
                Application.Quit(2);
                return;
            }
            var game=FindAnyObjectByType<Journey>();
            game.StartCoroutine(game.DemoImportTrial(args[at+1],args[at+2]));
        }

        IEnumerator DemoImportTrial(string folder,string stage)
        {
            void Check(bool valid,string reason)
            {
                if(valid)return;
                Application.Quit(3);
                throw new InvalidOperationException("Demo import "+stage+" failed: "+reason);
            }
            yield return new WaitForSecondsRealtime(1);
            bool demo=stage is "seed" or "demo";
            Check(stage is "seed" or "cancel" or "copy" or "restore" or "demo","unexpected stage");
            Check(Silent && !steam && !online && !SharedClock && !Playing && Page==Page.Title &&
                FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)==null &&
                SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Metal &&
                Screen.fullScreenMode==FullScreenMode.Windowed &&
                Screen.width==(stage=="cancel"?1440:1920) && Screen.height==1080,"window or isolation");
            Check(TokyoNetwork.Demo==demo && profilePrefix==(demo?"OtemachiDemo":"") &&
                journal.Tickets.Length==(demo?8:16) && Words.Codes.Length==10,"edition or profile");
            Time.timeScale=0;
            Text.Choose(0);

            // Only create the synthetic fixtures here. Each subsequent launch
            // relies on ordinary startup, with no fixture injection or reload.
            const string source="C,M,@O,@P,@Ttokyo-hibiya";
            const string prior="C,JB,@Tsuidobashi-kanda";
            const string merged="C,JB,M,@O,@P,@Ttokyo-hibiya,@Tsuidobashi-kanda";
            const string future="@Tfuture-journey";
            void CheckDemo()
            {
                Check(PlayerPrefs.GetString("OtemachiDemoTokyoJournal1")==source &&
                      !PlayerPrefs.HasKey("OtemachiDemoTokyoJournal1.1") &&
                      PlayerPrefs.GetInt("OtemachiDemoStamps")==5 &&
                      PlayerPrefs.GetInt("OtemachiDemoJourneys")==15,"demo save changed");
            }
            void CheckFull(bool copied)
            {
                string expected=copied?merged:prior;
                int mask=copied?7:2;
                CheckDemo();
                Check(PlayerPrefs.GetString("TokyoJournal1")==future &&
                      PlayerPrefs.GetString("TokyoJournal1.1")==expected &&
                      !PlayerPrefs.HasKey("TokyoJournal1.2") &&
                      PlayerPrefs.GetInt("Stamps")==mask && PlayerPrefs.GetInt("Journeys")==4,
                      "full save or reserved future slot");
                if(!demo)Check(journalKey=="TokyoJournal1.1" && journal.Export()==expected &&
                    journal.TicketCount==(copied?2:1) && Rider.Stamps==mask && Rider.Journeys==4,
                    "live journal or passenger");
            }
            void CheckEmpty(string reason)
            {
                Check(reviewingDemo && demoOffer!=null && demoMask==0 &&
                    demoChoice==null && demoFocus==-1,"preselection on "+reason);
            }
            IEnumerator Capture(string name,bool prompt=false)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                Check(Page==Page.Journal && reviewingDemo==prompt && !Playing && !online,"unexpected view "+name);
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),frame.EncodeToPNG());
                Destroy(frame);
                Debug.Log("[WindowTest] Import "+name);
            }
            if(stage is "seed" or "cancel")
            {
                Check(journal.Export()=="" && Rider.Stamps==0 && Rider.Journeys==0 &&
                    !PlayerPrefs.HasKey(LocalJournalKey(0)),"profile not fresh");
                if(!demo)
                {
                    CheckDemo();
                    PlayerPrefs.SetString(LocalJournalKey(0),future);
                    LoadJournal();
                    Check(journalKey==LocalJournalKey(1),"future slot selected for overwrite");
                }
                journal.Merge(demo?source:prior);
                Rider.Stamps=demo?5:2;
                Rider.Journeys=demo?15:4;
                StoreJournal();
                Save();
            }
            if(demo)
            {
                CheckDemo();
                Check(journal.Export()==source && journal.TicketCount==1 && Rider.Stamps==5 &&
                    Rider.Journeys==15 && journalKey=="OtemachiDemoTokyoJournal1","demo reload");
                if(stage=="demo")
                {
                    CheckFull(true);
                    Show(Page.Journal);
                    Check(demoOffer==null && !reviewingDemo,"demo offered to copy itself");
                    yield return Capture("Demo");
                }
            }
            else
            {
                bool restored=stage=="restore";
                CheckFull(restored);
                Show(Page.Journal);
                yield return null;
                Check((demoOffer==null)==restored && !reviewingDemo,"availability on journal entry");
                if(!restored)
                    Check(demoOffer.Count==6 && demoOffer.Lines=="M" && demoOffer.Tickets=="02" &&
                          demoOffer.Walk && demoOffer.Paper && demoOffer.AddedBits==5 &&
                          demoOffer.Result==merged,"incorrect list of additions");
                if(restored)
                {
                    Check(demoNotice==null,"stale notice");
                    yield return Capture("Restored");
                    CheckFull(true);
                }
                else if(stage=="cancel")
                {
                    ReviewDemoStamps();
                    CheckEmpty("first open");
                    yield return Capture("en-Confirm-4x3",true);
                    ConfirmDemoStamps();
                    CheckEmpty("empty confirmation");
                    ToggleDemoStamp(2);
                    Check(demoChoice?.Count==1 && demoChoice.Walk,"walk not selected");
                    CheckFull(false);
                    Back();
                    yield return null;
                    Check(Page==Page.Journal && !reviewingDemo && demoOffer!=null &&
                        demoMask==0 && demoChoice==null,"cancel retained selection or lost offer");
                    CheckFull(false);
                }
                else
                {
                    // The cancellation happened in the previous process.
                    yield return Capture("Before");
                    for(int i=0;i<Words.Codes.Length;i++)
                    {
                        Text.Choose(i);
                        // The offline profile label is resolved on review entry.
                        ReviewDemoStamps();
                        CheckEmpty(Words.Codes[i]);
                        Check(demoRecipient==L("demoImportOffline"),"profile language");
                        foreach(string key in new[]{"demoImport","demoImportTitle","demoImportBody","demoImportWarn",
                            "demoImportAccept","demoImportDone","demoImportFailed","demoImportProfile",
                            "demoImportOffline","demoImportShared","demoImportTip","demoImportNone",
                            "demoImportServices","demoImportPaper","demoImportNew","demoImportLocal"})
                            Check(L(key)!=key && !string.IsNullOrWhiteSpace(L(key)),"missing label "+key);
                        yield return Capture(Words.Codes[i]+"-Confirm",true);
                        ConfirmDemoStamps();
                        CheckEmpty("empty in "+Words.Codes[i]);
                        CheckFull(false);
                        // Cancel a populated selection on every pass. The next
                        // opening must never inherit any of these choices.
                        ToggleDemoStamp(i%demoOffer.Count);
                        Check(demoChoice?.Count==1,"toggle before cancellation");
                        Back();
                        yield return null;
                        Check(!reviewingDemo && Page==Page.Journal && demoChoice==null && demoMask==0,
                            "review cancel");
                        CheckFull(false);
                    }
                    Text.Choose(0);
                    ReviewDemoStamps();
                    CheckEmpty("after all translations");
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    // Shift+Tab focuses the last item. Space twice clears
                    // it again. The visible outline distinguishes this
                    // capture from the unfocused English opening state.
                    DemoStampKey(-1);
                    Check(demoFocus==5 && demoChoice==null,"moving focus selected a stamp");
                    DemoStampKey(0);
                    Check(demoChoice?.Count==1 && demoChoice.AddedBits==4,"keyboard selection");
                    DemoStampKey(0);
                    ConfirmDemoStamps();
                    CheckFull(false);
                    Check(reviewingDemo && demoChoice==null && demoMask==0 && demoFocus==5,
                          "empty selection saved");
                    yield return Capture("Empty",true);
                    // Copy the paper ticket and the third seaside stamp only.
                    DemoStampKey(-1,true);
                    Check(demoFocus==3,"previous nonempty row");
                    DemoStampKey(0);
                    DemoStampKey(1,true);
                    DemoStampKey(1);
                    DemoStampKey(0);
                    Check(demoChoice.Count==2 && demoChoice.Paper && demoChoice.AddedBits==4 &&
                          !demoChoice.Walk && demoChoice.Tickets=="" && demoChoice.Lines=="","subset preview");
                    yield return Capture("Selected",true);
                    ConfirmDemoStamps();
                    Check(!reviewingDemo && copiedCount==2 && demoOffer?.Count==4 &&
                          journal.Export()=="C,JB,@P,@Tsuidobashi-kanda" && Rider.Stamps==6 &&
                          PlayerPrefs.GetInt("Stamps")==6 && Rider.Journeys==4 &&
                          PlayerPrefs.GetString(journalKey)==journal.Export(),"selective save");
                    yield return Capture("Partial");
                    ReviewDemoStamps();
                    CheckEmpty("after partial copy");
                    yield return null;
                    ConfirmDemoStamps();
                    CheckEmpty("remaining marks");
                    Check(demoOffer.Count==4 && !demoOffer.Paper && demoOffer.AddedBits==1 &&
                          journal.Export()=="C,JB,@P,@Tsuidobashi-kanda" && Rider.Stamps==6,
                          "partial selection changed on reopening");
                    for(int i=0;i<demoOffer.Count;i++)ToggleDemoStamp(i);
                    Check(demoChoice.Count==4 && !demoChoice.Paper && demoChoice.AddedBits==1,
                          "second offer repeated the first");
                    yield return Capture("Remaining",true);
                    ConfirmDemoStamps();
                    CheckFull(true);
                    Check(!reviewingDemo && demoOffer==null && demoNotice=="demoImportDone","success notice");
                    yield return Capture("Copied");
                    Back();
                    Check(Page==Page.Title,"journal return");
                    Show(Page.Journal);
                    yield return null;
                    Check(demoOffer==null && !reviewingDemo,"duplicate offer");
                    CheckFull(true);
                }
            }
            Debug.Log("[WindowTest] PASS-Import "+stage+" "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
