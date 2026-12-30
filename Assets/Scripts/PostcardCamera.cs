using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Shiosai
{
    public sealed partial class Journey
    {
        PostcardRoll sessionRoll;
        PostcardRoll CurrentRoll()
        {
            // The native portrait probe supplies a separate disposable
            // profile and verifies the PNG on disk. Ordinary KCP rolls stay
            // in memory even when a disconnected passenger continues solo.
            if(prefs.Temporary
#if NSJ_NETWORK_LAB
                && profilePrefix.Length==0
#endif
                )return sessionRoll??=PostcardRoll.Temporary();
            string pref=Profile("PostcardFolder");
            string key=PlayerPrefs.GetString(pref);
            if(!Guid.TryParseExact(key,"N",out _))
            {
                key=Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(pref,key);
                PlayerPrefs.Save();
            }
            return new PostcardRoll(Application.persistentDataPath,key);
        }

        int shutterFrame=-1;
        bool exposing;
        Task<string> development;
        Postcard printer;
        bool TakingPicture=>exposing && shutterFrame==Time.frameCount;
        public bool Printing=>exposing || development!=null;
        public Postmark Caption()=>InTokyo?Postmark.Tokyo(Trip,LocalTime,BenchPortrait,ArrivalPortrait):
            Postmark.Shiosai(Rider.Station,Rider.Riding,Train,LocalTime);

        void CameraTick(Gamepad pad)
        {
            if(development!=null && development.IsCompleted)
            {
                var task=development;
                development=null;
                bool ok=task.Status==TaskStatus.RanToCompletion;
                if(!ok)PrintFailed(task.Exception);
                else if(Page==Page.Album)OpenRoll();
                else if(Page==Page.Ride)Say("cardSaved");
            }
            if(Page!=Page.Ride || !Playing || Printing || overlayActive || Recovering || HasInvitation ||
               !Application.isFocused || Application.isBatchMode)return;
            if(Press(Key.C) || pad?.leftStickButton.wasPressedThisFrame==true)Shutter();
        }

        void Shutter()
        {
            if(Printing || Page!=Page.Ride || overlayActive || Recovering || HasInvitation)return;
            shutterFrame=Time.frameCount;
            exposing=true;
            StartCoroutine(Expose(Caption()));
        }

        void PrintFailed(Exception error)
        {
            exposing=false;
            if(error!=null)Debug.LogWarning("Postcard unavailable ("+error.GetBaseException().GetType().Name+")");
            if(Page==Page.Ride)Say("cardFailed");
            if(Page==Page.Album)albumError=true;
        }

        IEnumerator Expose(Postmark label)
        {
            yield return new WaitForEndOfFrame();
            if(!TakingPicture || Page!=Page.Ride || overlayActive || Recovering || HasInvitation)
            {
                exposing=false;
                yield break;
            }
            // The camera can turn, or sharing can end, after the button
            // press. Do not grant a seal for a view lost before readback.
            if(label.Together && !Caption().Together)label=Caption();
            RenderTexture full=null,window=null;
            var active=RenderTexture.active;
            try
            {
                var roll=CurrentRoll();
                printer??=new Postcard(Resources.Load<TextAsset>("Postmark").bytes);
                int w=Screen.width,h=Screen.height;
                if(w<=0 || h<=0)throw new InvalidOperationException();
                full=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                window=RenderTexture.GetTemporary(Postcard.WindowWidth,Postcard.WindowHeight,0,
                    RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                float ratio=w*9f/(h*16f);
                var crop=new Vector2(Mathf.Min(1,1/ratio),Mathf.Min(1,ratio));
                Graphics.Blit(full,window,crop,(Vector2.one-crop)*.5f);
                var now=DateTime.UtcNow;
                if(SystemInfo.supportsAsyncGPUReadback)
                {
                    var source=window;
                    AsyncGPUReadback.Request(source,0,TextureFormat.RGBA32,request=>{
                        try
                        {
                            if(!this)return;
                            if(request.hasError){PrintFailed(null);return;}
                            Develop(request.GetData<Color32>().ToArray(),label,roll,now,SystemInfo.graphicsUVStartsAtTop);
                        }
                        catch(Exception ex){PrintFailed(ex);}
                        finally{RenderTexture.ReleaseTemporary(source);}
                    });
                    window=null;
                }
                else
                {
                    RenderTexture.active=window;
                    var copy=new Texture2D(window.width,window.height,TextureFormat.RGBA32,false);
                    try
                    {
                        copy.ReadPixels(new Rect(0,0,window.width,window.height),0,0,false);
                        Develop(copy.GetPixels32(),label,roll,now,false);
                    }
                    finally{Destroy(copy);}
                }
            }
            catch(Exception ex){PrintFailed(ex);}
            finally
            {
                RenderTexture.active=active;
                if(window)RenderTexture.ReleaseTemporary(window);
                if(full)RenderTexture.ReleaseTemporary(full);
            }
        }

        void Develop(Color32[] photo,Postmark label,PostcardRoll roll,DateTime now,bool flip)
        {
            var press=printer;
            development=Task.Run(()=>roll.Save(press.Develop(photo,label,flip),now));
            exposing=false;
        }
    }
}
