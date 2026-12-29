// This probe is injected only in an offline Mac player with the audio mixer disabled.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static Shiosai.CounterJourney.Step;

namespace Shiosai
{
    public sealed partial class Journey
    {
        IEnumerator CheckCounter(string directory,bool restart)
        {
            yield return new WaitForSecondsRealtime(.8f);
            if(!Silent || FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null ||
                Application.identifier!="jp.shiosai.windowtrial" || !Directory.Exists(directory))
                throw new InvalidOperationException("Wrong test identity");
            profilePrefix="Test.Window.";
            if(!restart)PlayerPrefs.DeleteKey(Profile("TokyoJournal1"));
            LoadJournal();
            ApplyVideo(VideoSettings.Preset(3));
            var kb=InputSystem.AddDevice<Keyboard>();
            kb.MakeCurrent();
            void KeyState(params Key[] keys)=>InputSystem.QueueStateEvent(kb,new KeyboardState(keys));
            IEnumerator Shot(string name)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                var t=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(directory,name+".png"),t.EncodeToPNG());
                Destroy(t);
                Debug.Log("[WindowTest] "+name+" "+Fare?.Phase+" journal="+journal.Export());
            }
            Text.Choose(0);
            Visit("M","大手町");
            if(restart)
            {
                if(!journal.Kept || !journal.Has(Trip.Line) || journal.TicketCount!=0)
                    throw new InvalidOperationException("Wrong journey after restart");
                Show(Page.Journal);
                yield return Shot("journal");
                KeyState(Key.B);
                yield return Shot("kept");
                if(!ReadingSouvenir)throw new InvalidOperationException("Paper not displayed");
                Debug.Log("[WindowTest] PASS-CounterRestart "+Application.version);
                Application.Quit(0);yield break;
            }
            if(journal.Kept)throw new InvalidOperationException("Dirty profile");
            var t=Trip;
            void Walk(float x,float z)
            {
                var d=new Vector3(x,0,z)-t.Hub.Position;
                d.y=0;
                int n=Mathf.CeilToInt(d.magnitude/.14f);
                t.Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg-t.Hub.Bearing;
                for(int i=0;i<n;i++){t.Walk(Vector2.up,d.magnitude/n);ObserveFare();}
                if(Vector2.Distance(new(x,z),new(t.Hub.Position.x,t.Hub.Position.z))>.02f)
                    throw new InvalidOperationException("Blocked at "+t.Hub.Position);
            }
            void Check(CounterJourney.Step phase)
            {
                if(Fare.Phase!=phase || journal.Kept!=(phase==Stamped))throw new InvalidOperationException("Expected "+phase);
            }
            yield return Shot("start");
            Walk(219.34f,t.Hub.Position.z);Walk(219.34f,185);Walk(212,185);Walk(212,192.4f);
            yield return Shot("hall");
            Walk(212,196.3f);t.Pitch=5;
            yield return new WaitForSecondsRealtime(.7f);
            for(int i=0;i<Words.Codes.Length;i++)
            {
                Text.Choose(i);
                yield return Shot("window"+i);
            }
            Text.Choose(0);
            if(!Fare.AtWindow)throw new InvalidOperationException("Missed window");
            KeyState(Key.E);
            yield return null;yield return null;
            KeyState();
            Check(Issued);
            while(city.WindowTime<.59f)yield return null;
            yield return Shot("offer");
            while(city.WindowTime<1.25f)yield return null;
            yield return Shot("issued");
            Walk(212,185);Walk(219.34f,185);t.Yaw=-t.Hub.Bearing;
            reveal=0;
            yield return Shot("gates");
            Walk(219.34f,189.7f);Check(Clipped);
            yield return Shot("clipped");
            Walk(219.34f,241);Walk(216.73f,241);
            reveal=0;t.Skip();
            yield return Shot("boarding");
            KeyState(Key.E);yield return null;yield return null;KeyState();
            Check(Aboard);
            t.Yaw=3;
            t.Advance(t.Dwell+8);
            yield return Shot("saloon");
            t.Advance(t.Run);t.Advance(4);
            yield return Shot("arrival");
            Check(Tokyo);
            KeyState(Key.E);yield return null;yield return null;KeyState();
            yield return Shot("stamped");
            Check(Stamped);
            if(!journal.Has(t.Line) || journal.TicketCount!=0)throw new InvalidOperationException("Wrong stamps");
            Debug.Log("[WindowTest] PASS-Counter "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
