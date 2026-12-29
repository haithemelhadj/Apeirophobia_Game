using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The landing is dry. A ramp descends beneath the intake bridge.
    public sealed class DrownedPump : MonoBehaviour
    {
        public Transform[] doors, needles, steam;
        public Transform inlet, floatGuide, pin, buoy, bird, ladder, gate, exit, leak;
        public Renderer pool;
        public Light pilot;
        public BoxCollider deepStop, deck, deckLeft, jetStop;
        public AudioSource chamber, water, spray;
        public AudioClip splash;
        public enum Beat { Dormant, Full, Drain, Shallows, Released, Fill, Ladder, Climb, Bridge, Safe }
        public Beat Stage { get; private set; }
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public float Darkness => Mathf.Clamp01(1-Mathf.Abs(fade-.48f)/.48f);
        public float Depth { get; private set; }
        public float Noise { get; private set; }
        public float Steam { get; private set; }
        public bool Complete => Stage==Beat.Safe;

        PromisePassage passage;
        TheoMotor motor;
        TheoGait gait;
        TheoContact hands;
        LanternKeeper keeper;
        MaterialPropertyBlock sheet;
        Vector3 latched, closed, first, climbFrom;
        float clock, age, fade, pulse, listen, heardZ, splashTime, climbDuration;
        bool outward, noticed, introduced, answered, blocked;
        static readonly int Wake=Shader.PropertyToID("_Wake");
        static readonly int Fold=Shader.PropertyToID("_Fold");
        static readonly int Origin=Shader.PropertyToID("_Origin");
        float Centre => pool.transform.position.z;
        float Edge => ladder.position.z;
        bool InBasin => Stage==Beat.Shallows || Stage==Beat.Released;
        bool Masked => pulse>3.42f && pulse<6.22f;

        public void Initialize(PromisePassage story, TheoMotor movement, TheoGait pose, TheoContact contact)
        {
            passage=story;
            motor=movement;
            gait=pose;
            hands=contact;
            keeper=story.boiler.keeper;
            sheet=new MaterialPropertyBlock();
            latched=pin.position;
            closed=gate.position;
            first=bird.position;
            gait.Foley.Planted+=Hear;
        }

        void OnDestroy()
        {
            if (gait && gait.Foley) gait.Foley.Planted-=Hear;
        }

        public void ResetRoom()
        {
            Stage=Beat.Dormant;
            Prompt=null;
            Point=null;
            clock=age=fade=pulse=listen=Noise=Steam=0;
            noticed=introduced=answered=blocked=false;
            Depth=1;
            splashTime=-1;
            if (keeper) keeper.gameObject.SetActive(false);
            foreach (var panel in doors) panel.localPosition=Vector3.zero;
            chamber.Stop();
            spray.Stop();
            water.Stop();
            deepStop.enabled=true;
            deck.enabled=deckLeft.enabled=jetStop.enabled=false;
            sheet.Clear();
            sheet.SetVector(Origin,new Vector4(-4.86f,0,Centre,0));
            foreach(var t in steam) t.localScale=Vector3.zero;
            Pose();
        }

        void Set(Beat next)
        {
            Stage=next;
            age=0;
        }

        void Pose()
        {
            float lift=Mathf.SmoothStep(0,1,Depth);
            float surface=Mathf.Lerp(-.463f,.003f,lift);
            var t=pool.transform;
            t.position=new Vector3(t.position.x,surface,t.position.z);
            float progress=Stage==Beat.Released ? Mathf.SmoothStep(0,1,age/.5f) : Stage>Beat.Released ? 1 : 0;
            float current=Stage==Beat.Released ? Mathf.SmoothStep(0,1,age/5.6f) : Stage>=Beat.Fill ? 1 : 0;
            float drift=Stage<=Beat.Drain ? 0 : Stage==Beat.Shallows ? Mathf.SmoothStep(0,1,age/7) : 1;
            float at=Mathf.Lerp(first.z,floatGuide.position.z-.54f,drift*(1-current));
            bird.position=new Vector3(first.x+.092f*Mathf.Sin(clock*1.34f),surface+.012f+.009f*Mathf.Sin(3*clock),at);
            bird.rotation=Quaternion.Euler(Mathf.Sin(clock*2)*5,90+current*173+9*Mathf.Sin(clock),3*Mathf.Cos(clock*2.7f));
            sheet.SetVector(Fold,new Vector4(bird.position.x,at,0,0));
            pool.SetPropertyBlock(sheet);
            pin.localRotation=Quaternion.Euler(0,90,progress*93);
            pin.position=latched+Vector3.up*progress*.147f;
            buoy.position=floatGuide.position+Vector3.up*(.294f+progress*(.111f+.616f*lift));
            gate.position=closed+Vector3.up*(3.21f*progress*lift);
            inlet.rotation=Quaternion.Euler(0,90,273*(1-lift));
            for(int i=0;i<needles.Length;i++)
                needles[i].rotation=Quaternion.Euler(0,90,Mathf.Lerp(155,23,i==0 ? lift : 1-lift)+Mathf.Sin(clock*4)*1.85f);
            pilot.intensity=.45f+1.86f*progress*lift;
            float beat=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.02f,3.55f,pulse))
                *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.16f,6.55f,pulse)));
            chamber.volume=Stage==Beat.Drain || Stage==Beat.Fill ? .74f : .117f+.59f*beat;
        }

        void Hear(TheoFoley.Contact step)
        {
            if (!InBasin || fade>0 || Time.time-splashTime<.09f) return;
            Vector3 pos=motor.transform.position;
            if (pos.z<Edge+1.04f || pos.y>-.41f) return;
            splashTime=Time.time;
            float level=step.sneaking ? .24f : step.running ? .94f : .66f;
            sheet.SetVector(Wake,new Vector4(pos.x,pos.z,splashTime,level));
            water.transform.position=pos;
            water.pitch=.92f+.16f*Mathf.Sin(clock*11.4f);
            water.PlayOneShot(splash,level);
            if (Masked || step.sneaking || hands.Busy) return;
            heardZ=pos.z;
            listen=2.85f;
            Noise+=step.running ? .82f : .34f;
        }

        void Watch(Vector3 pos,float dt)
        {
            listen=Mathf.Max(0,listen-dt);
            float z=listen>0 ? Mathf.Clamp(heardZ,Centre-3.51f,Centre+2) : Centre+(outward ? 2 : -3.51f);
            var target=new Vector3(-1.04f,deck.transform.position.y+deck.size.y*.5f,z);
            float delta=Mathf.Abs(keeper.Position.z-z);
            bool pause=listen>0 && delta<.24f;
            if (delta<.14f && listen<=0) outward=!outward;
            keeper.Move(target,pause ? pos : target,pause ? 0 : listen>0 ? 1.55f : .78f,dt,
                pause ? LanternKeeper.Motion.Inspect : LanternKeeper.Motion.Listen);
            bool close=Mathf.Abs(keeper.Position.z-pos.z)<1.42f && pos.z>Edge+1;
            Noise=Mathf.Max(0,Noise-dt*(Masked ? 1.36f : .26f));
            if (close && !Masked && listen>0 && motor.CrouchAmount<.66f && !hands.Busy)
                Noise+=dt*.62f;
            if (Noise>.37f && !noticed)
            {
                noticed=true;
                gait.HearSound(keeper.Position,9,.62f,true);
                passage.Say("He heard the water.",1.75f);
            }
            if (Noise<.11f) noticed=false;
            if (Noise>=1 && !hands.Busy)
            {
                passage.Thud(keeper.Position,.93f);
                fade=.96f;
            }
        }

        void BeginPatrol()
        {
            outward=false;
            listen=Noise=0;
            keeper.ResetRoute(new Vector3(-1.04f,deck.transform.position.y+deck.size.y*.5f,Centre),true,laneCentre:-1.04f,raised:true,farLimit:exit.position.z-Centre+.33f);
        }

        void Operate()
        {
            passage.Latch(inlet.position);
            if (Stage==Beat.Full)
            {
                Set(Beat.Drain);
                passage.Roll(inlet.position,.41f);
                passage.Say("You used to race it to the far end.",3.8f);
            }
            else
            {
                Set(Beat.Fill);
                deepStop.enabled=true;
                passage.Roll(gate.position,.61f);
                passage.Say("You always waited at the top.");
            }
        }

        void Release()
        {
            Set(Beat.Released);
            passage.Latch(pin.position);
            passage.Say("Let it float. Back to the wheel.");
        }

        bool Offer(Vector3 where,string label,Keyboard keys,bool standing,System.Action action)
        {
            Point=where;
            Prompt=standing ? "E    "+label : "Stand to reach";
            if (!standing || keys==null || !keys.eKey.wasPressedThisFrame) return false;
            Vector3 retreat=Stage==Beat.Full ? Vector3.right*.43f : Vector3.zero;
            hands.StartReach(where,action,stepBack:retreat,careful:true);
            return true;
        }

        bool Ascend(float dt)
        {
            float t=Mathf.Clamp01(age/climbDuration);
            var top=new Vector3(ladder.position.x,deck.transform.position.y+deck.size.y*.5f+.026f,Edge+.59f);
            var foot=new Vector3(ladder.position.x,.022f,Edge-.32f);
            Vector3 target=Vector3.Lerp(climbFrom,foot,Mathf.SmoothStep(0,1,t/.28f));
            target.y+=Mathf.SmoothStep(0,top.y-foot.y,Mathf.InverseLerp(.26f,.8f,t));
            target.z=Mathf.Lerp(target.z,top.z,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.69f,.99f,t)));
            motor.FollowContact(target,0,dt,false);
            float motion=Mathf.Clamp01((t-.23f)/.74f);
            hands.SampleLadder(ladder.position,motion);
            if (t<1) return true;
            deck.enabled=deckLeft.enabled=true;
            motor.ResetPose();
            Set(Beat.Bridge);
            return true;
        }

        void Crossing(Vector3 pos,float dt)
        {
            float distance=jetStop.transform.position.z-pos.z;
            bool atPipe=Mathf.Abs(distance)<.62f;
            // Allow Theo to finish a crossing if the jet starts while he is inside it.
            bool discharge=age%5.3f<2.59f;
            Steam=Mathf.MoveTowards(Steam,discharge ? 1 : 0,dt*5);
            if (!discharge || distance<-.63f) blocked=false;
            else if (!atPipe && distance>.63f) blocked=true;
            jetStop.enabled=blocked;
            spray.volume=Steam*.38f;
            foreach(var cloud in steam) cloud.localScale=new Vector3(2.02f,2.74f,1)*Steam;
            if (distance>0 && distance<2.6f) Prompt=blocked ? "Wait for the hiss to stop" : "Cross the gap";
            if (!answered && distance<-.66f)
            {
                answered=true;
                passage.Knock(exit.position,1);
                passage.Say("You knocked before I did.");
            }
            if (pos.z>=exit.position.z)
            {
                Set(Beat.Safe);
                chamber.Stop();
                water.Stop();
                spray.Stop();
            }
        }

        public bool Tick(Vector3 pos,Keyboard keys,bool standing,float dt,System.Action<Vector3> warp)
        {
            Point=null;
            Prompt=null;
            if (Stage==Beat.Dormant)
            {
                passage.Say("I folded it. You gave it wings.",3.3f);
                Set(Beat.Full);
                passage.Roll(doors[0].position);
                spray.volume=0;
                chamber.Play();
                spray.Play();
                BeginPatrol();
            }
            clock+=dt;
            age+=dt;
            pulse=Mathf.Repeat(clock,7.6f);
            if (clock<1.5f)
            {
                float split=Mathf.SmoothStep(0,1.91f,clock/.92f);
                doors[0].localPosition=Vector3.left*split;
                doors[1].localPosition=Vector3.right*split;
            }
            if (fade>0)
            {
                float before=fade;
                fade=Mathf.Max(0,fade-dt);
                if (before>.48f && fade<=.48f)
                {
                    motor.ResetPose();
                    warp(Stage==Beat.Released ? new Vector3(.78f,-.624f,floatGuide.position.z-.46f)
                                             : new Vector3(.74f,.023f,Edge-.47f));
                    BeginPatrol();
                    passage.Say("Slowly. He listens for the splashes.");
                }
                return true;
            }
            if (Stage==Beat.Drain || Stage==Beat.Fill)
            {
                bool fill=Stage==Beat.Fill;
                Depth=Mathf.MoveTowards(Depth,fill ? 1 : 0,dt*.271f);
                if (Depth==(fill ? 1 : 0))
                {
                    Set(fill ? Beat.Ladder : Beat.Shallows);
                    deepStop.enabled=fill;
                    passage.Latch(fill ? gate.position : pin.position);
                }
            }
            Pose();
            if (Stage>=Beat.Fill && keeper.gameObject.activeSelf)
            {
                float end=Depth<.84f ? closed.z-1.18f : exit.position.z+.17f;
                Vector3 go=new Vector3(-1.04f,closed.y,end);
                keeper.Move(go,go,1.59f,dt,LanternKeeper.Motion.Rounds);
                if (keeper.Position.z>=exit.position.z) keeper.gameObject.SetActive(false);
            }
            if (Stage==Beat.Climb) return Ascend(dt);
            if (Stage==Beat.Bridge)
            {
                Crossing(pos,dt);
                return false;
            }
            if (InBasin || Stage==Beat.Full || Stage==Beat.Drain) Watch(pos,dt);
            if (hands.Busy || fade>0) return false;
            bool reach=Mathf.Abs(pos.z-inlet.position.z)<1.06f;
            if (Stage==Beat.Full || Stage==Beat.Released && pos.z<Edge-.07f)
            {
                if (reach && pos.x<.36f)
                    return Offer(inlet.position,Stage==Beat.Full ? "Drain the basin" : "Raise the float",keys,standing,Operate);
                if (pos.z>inlet.position.z-1) Prompt="Move to the red wheel";
            }
            if (Stage==Beat.Shallows && pos.z<=Edge)
                Prompt=pos.x<.15f ? "Step toward the front of the pool" : "C    Follow the bird";
            if (InBasin && pos.z>Edge)
            {
                if (!introduced && pos.z>Edge+.74f)
                {
                    introduced=true;
                    passage.Knock(pin.position,0);
                    passage.Say("We moved when the pumps were loud.");
                }
                if (Stage==Beat.Shallows && Mathf.Abs(pos.z-pin.position.z)<.93f)
                {
                    if (pos.x<1.35f) return Offer(pin.position,"Free the float",keys,standing,Release);
                    Prompt="Move closer to the float";
                }
                else Prompt=Stage==Beat.Released ? "Back to the red wheel" :
                    Masked ? "The pump masks your steps" : "C    Wade quietly";
            }
            if (Stage==Beat.Ladder)
            {
                if (pos.z<Edge-1.41f || Mathf.Abs(pos.x-ladder.position.x)>.99f) Prompt="Move to the ladder";
                else
                {
                    Point=ladder.position+Vector3.up*.81f;
                    Prompt=standing ? "Space    Climb the ladder" : "Stand to climb";
                    if (standing && keys!=null && keys.spaceKey.wasPressedThisFrame)
                    {
                        deepStop.enabled=false;
                        climbFrom=pos;
                        climbDuration=2.06f+.96f*Vector3.Distance(pos,ladder.position);
                        passage.Latch(ladder.position,.25f);
                        Set(Beat.Climb);
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
