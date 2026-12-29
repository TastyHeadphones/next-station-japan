// Included only in an isolated, silent native Mac test player by check_mac_window.py.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Shiosai
{
    public sealed partial class Journey
    {
        IEnumerator CheckGlass(string directory)
        {
            Time.timeScale=0;
            hidden=true;
            Visit("M","大手町",1);
            hidden=true;
            if(Trip.Use()!=Action.Board)throw new InvalidOperationException("Glass test");
            Trip.Advance(Trip.Dwell-Trip.Time+17);
            Trip.Feet=new Vector3(-.05f,0,-8);Trip.Yaw=19;Trip.Pitch=-3;
            var settings=VideoSettings.Preset(2);
            settings.motionReduction=2;
            settings.angleStep=-4;
            Color32[] control=null;
            double noise=0;
            for(int step=0;step<6;step++)
            {
                settings.focus=step==2?2:0;
                settings.film=step==3?3:0;
                settings.grain=step==4?2:0;
                ApplyVideo(settings);
                for(int k=0;k<12;k++)yield return null;
                yield return new WaitForEndOfFrame();
                var t=ScreenCapture.CaptureScreenshotAsTexture();
                var pixels=t.GetPixels32();
                File.WriteAllBytes(Path.Combine(directory,"glass"+step+".png"),t.EncodeToPNG());
                Destroy(t);
                if(step==0){control=pixels;continue;}
                long delta=0;
                for(int i=0;i<control.Length;i++)delta+=Math.Abs(pixels[i].g-control[i].g);
                double mean=delta/(double)control.Length;
                Debug.Log("[WindowTest] Glass "+step+" mean green change "+mean);
                if(step==1)noise=mean;
                if((step==2 && mean<noise+4) || (step==3 && mean<noise+2) ||
                   (step==4 && mean<noise+.24) || (step==5 && mean>noise+.4))
                    throw new InvalidOperationException("Missing post effect "+step);
            }
            hidden=false;
            Time.timeScale=1;
        }

        IEnumerator CheckPrints(string directory,bool restart)
        {
            yield return new WaitForSecondsRealtime(1);
            if(!Silent || FindAnyObjectByType<AudioSource>(FindObjectsInactive.Include)!=null ||
                Application.identifier!="jp.shiosai.windowtrial" || !Directory.Exists(directory))
                throw new InvalidOperationException("Wrong test identity");
            void ScreenProof(string name)
            {
                var t=ScreenCapture.CaptureScreenshotAsTexture();
                if(name.StartsWith("album") || name=="restart")
                {
                    int sx=(int)(t.width*.5f-457*scale),sy=(int)(t.height*.5f-270*scale);
                    Color32 line=t.GetPixel(sx,sy);
                    int expected=name=="restart"?0x157978:Caption().Colour;
                    int colour=(line.r<<16)|(line.g<<8)|line.b;
                    if(colour!=expected)
                        throw new InvalidOperationException("Album colour "+colour.ToString("X6")+" expected "+expected.ToString("X6"));
                    Debug.Log("[WindowTest] Display line "+colour.ToString("X6"));
                }
                File.WriteAllBytes(Path.Combine(directory,name+".png"),t.EncodeToPNG());
                Destroy(t);
            }
            if(!restart)
            {
                PlayerPrefs.SetString(Profile("PostcardFolder"),Guid.NewGuid().ToString("N"));
                PlayerPrefs.Save();
            }
            var album=CurrentRoll();
            var options=VideoSettings.Preset(3);
            options.motionReduction=2;options.crowd=1;
            Hour=1;Weather=0;Season=1;
            Visit("M","大手町",1);
            ApplyVideo(options);
            Text.Choose(0);
            if(restart)
            {
                Show(Page.Pause);
                Show(Page.Album);
                if(prints.Length!=4 || !proof || albumError)throw new InvalidDataException("Restart");
                for(int i=3;i>=0;i--)
                {
                    if(!proof || albumError || !File.Exists(Path.Combine(directory,"print"+i+".png")) ||
                        !System.Linq.Enumerable.SequenceEqual(roll.Read(prints[plateIndex]),File.ReadAllBytes(Path.Combine(directory,"print"+i+".png"))))
                        throw new InvalidDataException("Read after restart");
                    Turn(1);
                }
                yield return new WaitForEndOfFrame();
                ScreenProof("restart");
                foreach(string id in prints)File.Delete(Path.Combine(roll.Folder,id));
                Directory.Delete(roll.Folder);
                PlayerPrefs.DeleteKey(Profile("PostcardFolder"));
                PlayerPrefs.Save();
                Debug.Log("[WindowTest] PASS-PostcardRestart "+Application.version);
                Application.Quit(0);yield break;
            }
            string platformTime=null;
            for(int n=0;n<4;n++)
            {
                switch(n)
                {
                    case 0:break;
                    case 1:
                        // Continue the very same visit. Move both the railway and
                        // the world clock ahead by two displayed minutes.
                        Trip.Advance(12);Clock+=12;
                        if(Trip.Use()!=Action.Board)throw new InvalidOperationException("Board");
                        Trip.Feet=new Vector3(.1f,0,2.71f);Trip.Yaw=-31;Trip.Pitch=-2;
                        options.focus=8;options.aperture=1;ApplyVideo(options);
                        break;
                    case 2:
                        Visit("JB","御茶ノ水",1);
                        if(Trip.Use()!=Action.Board)throw new InvalidOperationException("Crossing");
                        float elapsed=Trip.Dwell-Trip.Time+12;
                        Trip.Advance(elapsed);Clock+=elapsed;
                        Trip.Feet=new Vector3(.14f,0,-4.0f);Trip.Yaw=-70;Trip.Pitch=1;
                        options.focus=0;ApplyVideo(options);
                        break;
                    default:Begin();break;
                }
                for(int i=0;i<24;i++)yield return null;
                if(hidden || Printing)throw new InvalidOperationException("Capture setup");
                Say("home",2);
                yield return new WaitForEndOfFrame();
                ScreenProof("hud"+n);
                yield return null;
                string expected=Caption().Place,stamp=Caption().Time;
                if(n==0)platformTime=stamp;
                if(n==1 && stamp==platformTime)throw new InvalidOperationException("Frozen station clock");
                Shutter();Shutter();
                if(!TakingPicture)throw new InvalidOperationException("Shutter");
                float start=Time.realtimeSinceStartup;
                while(Printing && Time.realtimeSinceStartup-start<8)yield return null;
                var names=album.Index();
                if(names.Length!=n+1 || Printing || hidden || Page!=Page.Ride)throw new InvalidOperationException("Missing print");
                File.WriteAllBytes(Path.Combine(directory,"print"+n+".png"),album.Read(names[0]));
                Debug.Log("[WindowTest] Postcard "+n+" "+expected+" "+stamp+" "+names.Length+" "+(Time.realtimeSinceStartup-start));
                Show(Page.Pause);
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenProof("pause"+n);
                Show(Page.Album);
                if(!proof || albumError || prints.Length!=n+1)throw new InvalidOperationException("Photo album");
                for(int k=0;k<(n==2?10:1);k++)
                {
                    Text.Choose(k);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    ScreenProof("album"+n+"-"+k);
                }
                Text.Choose(0);
                Back();Back();
                if(Page!=Page.Ride || proof || prints.Length!=0)throw new InvalidOperationException("Left album");
            }
            yield return CheckGlass(directory);
            Debug.Log("[WindowTest] PASS-Postcards "+Application.version);
            Application.Quit(0);
        }
    }
}
#endif
