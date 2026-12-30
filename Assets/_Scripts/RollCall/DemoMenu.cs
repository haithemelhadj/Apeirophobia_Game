using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // Stable save IDs. Append rooms rather than reordering existing values.
    internal enum DemoRoom { Dorm, Library, Stacks, Promise, Hall, Fire, Pump, Lift, Wall, Tower }

    internal sealed partial class DemoMenu
    {
        enum Page { Title, Game, Pause, Controls, Settings, Credits, Confirm, Ending, End }
        enum Choice { Continue, New, Settings, Controls, Credits, Quit, Resume, Restart, Title,
            Volume, Sensitivity, Display, Back, Cancel, Accept, Replay }

        static readonly string[] Rooms = { "Dormitory", "Reading Room", "Shifting Stacks", "The Promise",
            "Serving Hatch", "Banked Fire", "Drowned Pump Room", "Empty Lift", "Listening Wall", "Clockwork Landing" };
        static readonly string[] Labels = { "Continue","New Game","Settings","Controls","Credits","Quit",
            "Resume","Restart Checkpoint","Main Menu","Master volume","Mouse sensitivity","Display","Back","Cancel","Confirm","Play Again" };
        static readonly Choice[] Start = { Choice.New,Choice.Settings,Choice.Controls,Choice.Credits,Choice.Quit };
        static readonly Choice[] Saved = { Choice.Continue,Choice.New,Choice.Settings,Choice.Controls,Choice.Credits,Choice.Quit };
        static readonly Choice[] Pause = { Choice.Resume,Choice.Restart,Choice.Settings,Choice.Controls,Choice.Title,Choice.Quit };
        static readonly Choice[] Options = { Choice.Volume,Choice.Sensitivity,Choice.Display,Choice.Back };
        static readonly Choice[] Confirm = { Choice.Cancel,Choice.Accept };
        static readonly Choice[] Return = { Choice.Back };
        static readonly Choice[] End = { Choice.Credits,Choice.Replay,Choice.Title,Choice.Quit };
        const string Slot="Apeirophobia.RollCall.v1.";
        const string Checkpoint=Slot+"room";
        readonly RollCall game;
        readonly TheoCamera orbit;
        readonly AudioSource paper, rain;
        readonly AudioClip rustle, weather;
        readonly float originalVolume, originalScale;
        readonly bool originalPause;
        readonly Texture2D veil;
        readonly float defaultSensitivity;
        int saved, selected, previous, volume, sensitivity, knocks, seconds;
        float since, fade, lastChange;
        bool paused, restoreLock;
        Page page, parent;
        Choice pending;
        CursorLockMode oldLock;
        Vector2 pointer;
        Vector3 cameraStart;
        Quaternion angleStart;
        float startingLens,doorLight,startingExtension;
        float Age => Time.unscaledTime-since;
        bool InTitle => page==Page.Title || (page!=Page.Game && page!=Page.Ending && page!=Page.End && parent==Page.Title);
        Choice[] Items => page switch {
            Page.Title => saved<0?Start:Saved, Page.Pause=>Pause, Page.Settings=>Options,
            Page.Confirm=>Confirm, Page.End=>End, _=>Return };
        public DemoMenu(RollCall owner,TheoCamera camera,PaperSignal signal)
        {
            game=owner;
            orbit=camera;
            oldLock=Cursor.lockState;
            originalVolume=AudioListener.volume;
            originalScale=Time.timeScale;
            originalPause=AudioListener.pause;
            defaultSensitivity=orbit.sensitivity;
            volume=Mathf.Clamp(PlayerPrefs.GetInt(Slot+"volume",85),0,100);
            sensitivity=Mathf.Clamp(PlayerPrefs.GetInt(Slot+"sensitivity",100),25,200);
            saved=PlayerPrefs.GetInt(Checkpoint,-1);
            if(saved<0 || saved>=Rooms.Length)saved=-1;
            Apply();
            if(!Application.isEditor && PlayerPrefs.HasKey(Slot+"fullscreen"))
                Screen.fullScreenMode=PlayerPrefs.GetInt(Slot+"fullscreen")==1?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
            paper=Source();
            rustle=signal.rustle;
            rain=Source();
            weather=Drizzle();
            rain.clip=weather;
            rain.volume=.29f;
            rain.loop=true;
            veil=MakeVeil();
            Title();
        }
        AudioSource Source()
        {
            var src=game.gameObject.AddComponent<AudioSource>();
            src.playOnAwake=false;
            src.ignoreListenerPause=true;
            src.spatialBlend=0;
            return src;
        }

        // Quiet filtered noise and droplets behind the title, with a seamless loop.
        static AudioClip Drizzle()
        {
            const int rate=22050, count=rate*9;
            var data=new float[count];
            var rng=new System.Random(23);
            float low=0,high=0;
            for(int i=0;i<count;i++)
            {
                float sample=(float)rng.NextDouble()-.5f;
                low+=(sample-low)*.033f;
                high+=(sample-high)*.46f;
                data[i]=(high*.19f+low*.46f)*(.72f+.17f*Mathf.Sin(4*Mathf.PI*i/count));
            }
            for(int j=0;j<204;j++)
            {
                int start=rng.Next(count);
                float frequency=.22f+.46f*(float)rng.NextDouble();
                for(int k=0;k<600;k++)
                    data[(start+k)%count]+=.045f*Mathf.Sin(k*frequency)*Mathf.Exp(-k*.012f)*Mathf.Min(1,k*.07f);
            }
            var clip=AudioClip.Create("Rain on the panes",count,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        void Apply()
        {
            AudioListener.volume=volume*.01f;
            orbit.sensitivity=defaultSensitivity*sensitivity*.01f;
        }

        public void Record(DemoRoom room)
        {
            if((int)room>saved) Save(room);
        }
        void Save(DemoRoom room)
        {
            saved=(int)room;
            PlayerPrefs.SetInt(Checkpoint,saved);
            PlayerPrefs.Save();
        }
        void Show(Page next,int highlight=0)
        {
            page=next;
            selected=highlight;
            pointer=Mouse.current?.position.ReadValue()??Vector2.zero;
            since=Time.unscaledTime;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }
        void Title()
        {
            Unfreeze();
            game.BeginAt(DemoRoom.Dorm);
            parent=Page.Title;
            Show(Page.Title);
            rain.Play();
            seconds=-1;
        }
        void Play(DemoRoom room)
        {
            rain.Stop();
            Unfreeze();
            game.BeginAt(room);
            Save(room);
            Show(Page.Game);
            fade=.48f;
        }
        void Unfreeze()
        {
            if(!paused)return;
            Time.timeScale=originalScale;
            AudioListener.pause=originalPause;
            paused=false;
        }
        void Freeze()
        {
            restoreLock=Cursor.lockState==CursorLockMode.Locked;
            paused=true;
            Time.timeScale=0;
            AudioListener.pause=true;
            parent=Page.Pause;
            Show(Page.Pause);
        }
        void Back()
        {
            if(page==Page.Pause)
            {
                Unfreeze();
                Show(Page.Game);
                if(restoreLock) Cursor.lockState=CursorLockMode.Locked;
            }
            else if(page==Page.End) Title();
            else if(page!=Page.Title) Show(parent,previous);
        }
        void Adjust(Choice choice,int direction)
        {
            if(choice==Choice.Volume)
            {
                volume=Mathf.Clamp(volume+5*direction,0,100);
                PlayerPrefs.SetInt(Slot+"volume",volume);
            }
            else if(choice==Choice.Sensitivity)
            {
                sensitivity=Mathf.Clamp(sensitivity+5*direction,25,200);
                PlayerPrefs.SetInt(Slot+"sensitivity",sensitivity);
            }
            else if(choice==Choice.Display && !Application.isEditor)
            {
                bool full=!Screen.fullScreen;
                Screen.fullScreenMode=full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
                PlayerPrefs.SetInt(Slot+"fullscreen",full?1:0);
            }
            else return;
            Apply();
            PlayerPrefs.Save();
            paper.PlayOneShot(rustle,.1f);
        }
        void Choose(Choice choice)
        {
            paper.PlayOneShot(rustle,.18f);
            switch(choice)
            {
                case Choice.Continue: Play((DemoRoom)saved); break;
                case Choice.New when saved<0:
                case Choice.Replay: Play(DemoRoom.Dorm); break;
                case Choice.Resume:
                case Choice.Back:
                case Choice.Cancel: Back(); break;
                case Choice.Settings:
                case Choice.Controls:
                case Choice.Credits:
                    previous=selected;
                    parent=page;
                    Show(choice==Choice.Settings?Page.Settings:choice==Choice.Controls?Page.Controls:Page.Credits);
                    break;
                case Choice.Volume: case Choice.Display: case Choice.Sensitivity:
                    Adjust(choice,1); break;
                case Choice.Accept:
                    if(pending==Choice.Quit)
                    {
                        Unfreeze();
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying=false;
#else
                        Application.Quit();
#endif
                    }
                    else if(pending==Choice.Title) Title();
                    else Play(pending==Choice.Restart?(DemoRoom)saved:DemoRoom.Dorm);
                    break;
                default:
                    pending=choice;
                    previous=selected;
                    parent=page;
                    Show(Page.Confirm);
                    break;
            }
        }

        public bool Tick(Keyboard keys,bool reading)
        {
            if(page==Page.Game)
            {
                fade=Mathf.Max(0,fade-Time.unscaledDeltaTime);
                if(keys==null || reading)return false;
                if(keys.escapeKey.wasPressedThisFrame){Freeze();return true;}
                if(keys.rKey.wasPressedThisFrame)
                {
                    Freeze();
                    selected=1;
                    Choose(Choice.Restart);
                    return true;
                }
                return false;
            }
            if(page==Page.Ending)
            {
                game.EndPose(Time.deltaTime);
                if(knocks<2 && Age>=6.8f+knocks*PaperSignal.KnockInterval)
                    game.FinalKnock(knocks++);
                if(Age>=13.8f)
                {
                    Show(Page.End);
                    parent=Page.End;
                }
                return true;
            }
            if(InTitle)
            {
                float t=Time.unscaledTime;
                game.room.Swing(6.5f*Mathf.Cos(t*Mathf.PI),Mathf.Sin(t*.62f)*2);
                if(seconds!=(int)t)
                {
                    if(seconds>=0 && game.escapement.Length>0)
                        paper.PlayOneShot(game.escapement[seconds%game.escapement.Length],.052f);
                    seconds=(int)t;
                }
            }
            var rows=Items;
            if(keys!=null)
            {
                if(keys.escapeKey.wasPressedThisFrame){Back();return true;}
                int dir=keys.downArrowKey.wasPressedThisFrame||keys.sKey.wasPressedThisFrame?1:
                    keys.upArrowKey.wasPressedThisFrame||keys.wKey.wasPressedThisFrame?-1:0;
                if(dir!=0)Select((selected+dir+rows.Length)%rows.Length);
                if(page==Page.Settings)
                {
                    if(keys.leftArrowKey.wasPressedThisFrame||keys.aKey.wasPressedThisFrame)Adjust(rows[selected],-1);
                    if(keys.rightArrowKey.wasPressedThisFrame||keys.dKey.wasPressedThisFrame)Adjust(rows[selected],1);
                }
                if(keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)
                {
                    Choose(rows[selected]);
                    return true;
                }
            }
            var mouse=Mouse.current;
            if(mouse==null)return true;
            var next=mouse.position.ReadValue();
            bool click=mouse.leftButton.wasPressedThisFrame;
            if(next==pointer && !click)return true;
            pointer=next;
            var position=new Vector2(next.x,Screen.height-next.y)/Scale;
            for(int i=0;i<rows.Length;i++)
            {
                Rect row=Row(i);
                if(!row.Contains(position))continue;
                Select(i);
                if(click)
                {
                    if(page==Page.Settings && i<3) Adjust(rows[i],position.x<row.xMax-123?-1:1);
                    else Choose(rows[i]);
                }
                break;
            }
            return true;
        }

        void Select(int row)
        {
            if(selected==row)return;
            selected=row;
            lastChange=Time.unscaledTime;
            paper.PlayOneShot(rustle,.062f);
        }

        public void Finale()
        {
            knocks=0;
            cameraStart=game.view.transform.position;
            angleStart=game.view.transform.rotation;
            startingLens=game.view.fieldOfView;
            startingExtension=orbit.Extension;
            doorLight=game.promise.landing.glow[3].intensity;
            Show(Page.Ending);
        }

        public bool CameraOwnsFrame()
        {
            if(page==Page.Game)return false;
            var view=game.view;
            if(InTitle)
            {
                float t=Time.unscaledTime*.158f;
                Vector3 eye=new Vector3(5.75f,1.53f,3.44f+.175f*Mathf.Sin(t));
                var look=new Vector3(-1.06f,1.32f+.024f*Mathf.Sin(t*1.76f),8.4f);
                view.fieldOfView=41;
                view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
            }
            else if(page==Page.Ending)
            {
                float u=Mathf.SmoothStep(0,1,Age/4.32f);
                orbit.SetExtension(Mathf.Lerp(startingExtension,0,u));
                game.promise.landing.glow[3].intensity=Mathf.Lerp(doorLight,.27f,u);
                Vector3 eye=game.transform.position+new Vector3(3.48f,1.03f,-1.62f);
                var look=game.transform.position+new Vector3(0,.867f,.38f);
                view.transform.SetPositionAndRotation(Vector3.Lerp(cameraStart,eye,u),
                    Quaternion.Slerp(angleStart,Quaternion.LookRotation(look-eye),u));
                view.fieldOfView=Mathf.Lerp(startingLens,37,u);
            }
            return true;
        }

        public void Dispose()
        {
            Unfreeze();
            AudioListener.volume=originalVolume;
            Cursor.lockState=oldLock;
            if(rain)rain.Stop();
            Object.Destroy(veil);
            Object.Destroy(weather);
        }
    }
}
