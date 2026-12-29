using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The keeper shares his actor with the gallery below. The lift has a single
    // coordinate: a metre of cable on one side costs a metre on the other.
    public sealed class EmptyLift : MonoBehaviour
    {
        public enum Beat { Dormant, Gallery, Brake, Equalize, Rewind, Extend, Crossing, Depart, Landing, Climb, Safe }
        public Beat Stage { get; private set; }
        public Transform[] leaves, weights, cradles, shelters, signals;
        public Transform nearCar, farCar, wheel, dial, handle, span, bag, flap, secondBird, ladder, exit;
        public Transform[] ropes;
        public BoxCollider nearFloor, farFloor, transfer, nearEdge, farEdge, ladderStop, top, topStop;
        public AudioSource winch;
        public Light cabinLamp;
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public int Loaded { get; private set; }
        public int Carried { get; private set; }
        public float Darkness => Mathf.Clamp01(1-Mathf.Abs(fade-.52f)/.52f);
        public float Travel { get; private set; }

        const float Patrol=246.31f, Lane=-2.2f, Window=.22f;
        readonly Vector3[] home=new Vector3[2];
        readonly int[] slots=new int[2];
        float low, high, shaft, age, timer, fade, danger, sound, heard, grace, slide, climbTime;
        bool forward, noticed, clicked, replied, arrived;
        Vector3 foot, leftLimit, rightLimit, birdRest;
        Quaternion closed;
        float opening;
        public float SatchelFocus => Stage==Beat.Depart
            ? Mathf.SmoothStep(0,1,opening)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.07f,4.61f,age))) : 0;
        TheoMotor motor;
        TheoContact hands;
        TheoGait gait;
        PromisePassage story;
        LanternKeeper keeper;
        float Mid => (high-low)*.5f;
        bool Aligned => Mathf.Abs(Travel-Mid)<=Window;

        public void Initialize(PromisePassage passage,TheoMotor controller,TheoGait actor,TheoContact reach)
        {
            story=passage;
            motor=controller;
            gait=actor;
            hands=reach;
            keeper=story.boiler.keeper;
            low=nearCar.position.y;
            high=farCar.position.y;
            shaft=wheel.position.y;
            leftLimit=nearEdge.transform.position;
            rightLimit=farEdge.transform.position;
            closed=flap.localRotation;
            birdRest=secondBird.localPosition;
            for(int i=0;i<2;i++) home[i]=weights[i].position;
        }

        void Begin(Beat beat)
        {
            Stage=beat;
            age=0;
        }

        public void Restore()
        {
            Begin(Beat.Dormant);
            timer=fade=danger=sound=grace=slide=Travel=0;
            forward=noticed=clicked=replied=arrived=false;
            Loaded=0;
            Carried=-1;
            Point=null;
            Prompt=null;
            for(int i=0;i<2;i++)
            {
                slots[i]=-1;
                weights[i].position=home[i];
                leaves[i].localPosition=Vector3.zero;
                signals[i].gameObject.SetActive(false);
            }
            nearEdge.transform.position=leftLimit;
            farEdge.transform.position=rightLimit;
            opening=0;
            flap.localRotation=closed;
            secondBird.localPosition=birdRest;
            secondBird.gameObject.SetActive(false);
            winch.Stop();
            winch.volume=0;
            nearFloor.enabled=nearEdge.enabled=ladderStop.enabled=true;
            farFloor.enabled=transfer.enabled=farEdge.enabled=top.enabled=topStop.enabled=false;
            Pose();
        }

        static void Height(Transform t,float value)
        {
            Vector3 v=t.position;
            v.y=value;
            t.position=v;
        }

        void Pose()
        {
            Height(nearCar,low+Travel);
            Height(farCar,high-Travel);
            for(int i=0;i<2;i++)
            {
                if(slots[i]>=0) weights[i].position=cradles[slots[i]].position;
                float y=(i==0 ? nearCar : farCar).position.y+2.13f;
                Height(ropes[i],y);
                ropes[i].localScale=new Vector3(1,shaft-y,1);
            }
            wheel.rotation=Quaternion.Euler(0,90,-Travel*41f);
            dial.rotation=Quaternion.Euler(0,90,67*(1-Travel/Mid));
            float pressure=Stage==Beat.Equalize ? Mathf.Clamp01(age*3) : 0;
            handle.localRotation=Quaternion.Euler(0,90,Mathf.Lerp(32,-31,pressure));
            var v=span.position;
            v.x=Mathf.Lerp(-3.56f,nearCar.position.x,slide);
            span.position=v;
            cabinLamp.intensity=1.3f+.61f*slide;
        }

        void LateUpdate()
        {
            if(!motor || Carried<0) return;
            var t=weights[Carried];
            t.position=motor.transform.position+new Vector3(.068f,.164f-.095f*motor.CrouchAmount,
                -.209f+.013f*Mathf.Sin(timer*9));
        }

        void StartWatch()
        {
            danger=sound=0;
            noticed=forward=false;
            keeper.ResetRoute(new Vector3(Lane,low,Patrol),true,laneCentre:Lane,raised:true,farLimit:3.05f);
        }

        void Watch(Vector3 pos,float dt)
        {
            grace=Mathf.Max(0,grace-dt);
            sound=Mathf.Max(0,sound-dt);
            bool exposed=pos.z>242.93f && pos.z<249.41f && grace<=0;
            bool hiding=false;
            if(motor.CrouchAmount>.62f)
                foreach(var panel in shelters)
                    if(pos.x>panel.position.x && Mathf.Abs(pos.z-panel.position.z)<.84f) hiding=true;
            if(exposed && !hiding && motor.RunAmount>.26f)
            {
                heard=pos.z;
                sound=2.32f;
            }
            float goal=sound>0 ? heard : Patrol+(forward?2.99f:-3.47f);
            bool close=Mathf.Abs(keeper.Position.z-goal)<.18f;
            if(close && sound<=0) forward=!forward;
            var target=new Vector3(Lane,low,goal);
            bool inspect=sound>0 && close;
            keeper.Move(target,inspect?pos:target,inspect?0:sound>0?1.61f:.87f,dt,
                inspect?LanternKeeper.Motion.Inspect:LanternKeeper.Motion.Listen);
            float offset=pos.z-keeper.Position.z;
            bool facing=offset*keeper.Forward.z>0 || inspect;
            bool seen=exposed && !hiding && Mathf.Abs(offset)<(facing ? 2.17f : .71f);
            bool rushing=exposed && sound>0 && motor.RunAmount>.26f;
            danger=Mathf.Clamp01(danger+dt*(rushing?1.72f:seen?(motor.CrouchAmount>.61f?.65f:1.36f):-1.28f));
            if(danger>.32f && !noticed)
            {
                noticed=true;
                gait.HearSound(keeper.Position,9,.62f,true);
            }
            if(danger<.08f) noticed=false;
            if(danger>=1 && !hands.Busy)
            {
                story.Thud(keeper.Position,.91f);
                fade=1.04f;
            }
        }

        bool Reach(Vector3 point,string action,Keyboard keys,bool standing,System.Action touch)
        {
            Point=point;
            Prompt=standing ? "E    "+action : "Stand to reach";
            if(!standing || keys==null || !keys.eKey.wasPressedThisFrame) return false;
            hands.StartReach(point,touch,careful:true);
            return true;
        }

        void Load()
        {
            int i=Carried;
            slots[i]=Loaded;
            weights[i].position=cradles[Loaded].position;
            signals[Loaded].gameObject.SetActive(true);
            story.Latch(weights[i].position);
            Carried=-1;
            Loaded++;
            if(Loaded==2)
            {
                Begin(Beat.Brake);
                story.Say("You used to tell me when to stop.");
            }
            else story.Say("One more. There were always two.");
        }

        bool Gallery(Vector3 pos,Keyboard keys,bool standing,float dt)
        {
            Watch(pos,dt);
            if(fade>0 || hands.Busy) return false;
            if(Carried>=0)
            {
                var slot=cradles[Loaded].position;
                if(Mathf.Abs(slot.z-pos.z)<.97f)
                    return Reach(slot+Vector3.up*.28f,"Set the weight",keys,standing,Load);
                Prompt="Take the weight to the lift";
            }
            else
            {
                for(int i=0;i<2;i++)
                {
                    int index=i;
                    if(slots[i]>=0 || Mathf.Abs(pos.z-home[i].z)>.83f) continue;
                    return Reach(home[i]+Vector3.up*.31f,"Take the weight",keys,standing,()=>{
                        Carried=index;
                        story.Latch(home[index],.27f);
                    });
                }
                Prompt=pos.z>249.41f ? "Find the brass weights under the lamps" : "C    Hide behind the iron screens";
            }
            if(danger>.35f) Prompt="Get behind a screen";
            return false;
        }

        void Drive(float dt,bool active)
        {
            winch.volume=Mathf.MoveTowards(winch.volume,active?.26f:0,dt*.84f);
            winch.pitch=Stage==Beat.Rewind?.67f:.88f;
        }

        bool Brake(Vector3 pos,Keyboard keys,bool standing)
        {
            if(Mathf.Abs(pos.z-handle.position.z)>.89f)
            {
                Prompt="Move to the brake";
                return false;
            }
            Point=handle.position+Vector3.up*.45f;
            Prompt=standing?"Hold F    Ease the brake":"Stand to reach";
            if(!standing || keys==null || !keys.fKey.isPressed) return false;
            clicked=false;
            nearFloor.enabled=false;
            Begin(Beat.Equalize);
            story.Roll(handle.position);
            return true;
        }

        bool Balance(Keyboard keys,float dt)
        {
            // On release the pawl catches only inside the painted sector.
            // Missing the tooth returns the car, never the collected ballast.
            if(Stage==Beat.Equalize)
            {
                if(age>.54f) Travel=Mathf.Min(Mid+.61f,Travel+dt*.538f);
                if(Aligned && !clicked)
                {
                    clicked=true;
                    story.Latch(wheel.position,.79f);
                }
                Prompt=Aligned ? "Release F" : "Hold F until the decks meet";
                if(keys==null || !keys.fKey.isPressed || Travel>=Mid+.6f)
                {
                    hands.ReleaseDoor();
                    if(Aligned)
                    {
                        Begin(Beat.Extend);
                        story.Roll(span.position,.48f);
                    }
                    else
                    {
                        Begin(Beat.Rewind);
                        story.Say("Let go when the needle reaches green.",2.7f);
                    }
                }
            }
            else if(Stage==Beat.Rewind) Travel=Mathf.MoveTowards(Travel,0,dt*1.06f);
            else
            {
                Travel=Mathf.MoveTowards(Travel,Mid,dt);
                slide=Mathf.SmoothStep(0,1,age/1.67f);
            }
            Pose();
            Vector3 mark=handle.position+new Vector3(.21f,-.104f,-.478f);
            if(Stage==Beat.Equalize)
            {
                var grip=handle.position+handle.up*.546f;
                hands.BraceDoor(mark,grip,0,Mathf.Clamp01(age*3),.56f,0,dt);
            }
            else
            {
                mark.y=nearCar.position.y+.021f;
                motor.FollowContact(mark,0,dt,false);
                if(Stage==Beat.Rewind && Travel==0 || Stage==Beat.Extend && slide==1)
                {
                    bool ready=Stage==Beat.Extend;
                    nearFloor.enabled=true;
                    nearEdge.enabled=false;
                    nearEdge.transform.position=ready ? leftLimit-Vector3.forward*2.657f : leftLimit;
                    nearEdge.enabled=true;
                    if(ready)
                    {
                        transfer.enabled=farFloor.enabled=farEdge.enabled=true;
                        story.Knock(bag.position,0);
                        story.Say("Something just stepped on.");
                    }
                    Begin(ready?Beat.Crossing:Beat.Brake);
                }
            }
            return true;
        }

        bool Leave(float dt)
        {
            slide=Mathf.SmoothStep(1,0,age/1.46f);
            float t=Mathf.InverseLerp(1.47f,4.63f,age);
            Travel=Mid*(1-Mathf.SmoothStep(0,1,t));
            Pose();
            float step=Mathf.SmoothStep(0,.465f,Mathf.InverseLerp(0,.83f,age));
            motor.FollowContact(new Vector3(foot.x,farCar.position.y+.022f,foot.z-step),
                Mathf.Lerp(-90,-8,Mathf.Clamp01(age/.63f)),dt,age<.83f);
            if(age>1.11f && !replied)
            {
                replied=true;
                story.Knock(nearCar.position,1);
            }
            if(t==1)
            {
                farFloor.enabled=true;
                farEdge.enabled=false;
                farEdge.transform.position=rightLimit-Vector3.forward*2.638f;
                farEdge.enabled=true;
                story.Latch(ladder.position);
                Begin(Beat.Landing);
            }
            return true;
        }

        bool Ascend(float dt)
        {
            float t=Mathf.Clamp01(age/climbTime);
            var rung=ladder.position;
            var target=Vector3.Lerp(foot,rung+new Vector3(0,.022f,-.324f),Mathf.SmoothStep(0,1,t/.26f));
            target.y+=Mathf.SmoothStep(0,1.36f,Mathf.InverseLerp(.26f,.8f,t));
            target.z=Mathf.Lerp(target.z,rung.z+.58f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.67f,1,t)));
            motor.FollowContact(target,0,dt,false);
            hands.SampleLadder(rung,Mathf.InverseLerp(.23f,.97f,t));
            if(t>=1)
            {
                motor.ResetPose();
                top.enabled=topStop.enabled=true;
                arrived=true;
                Begin(Beat.Landing);
            }
            return true;
        }

        public bool Tick(Vector3 pos,Keyboard keys,bool standing,float dt,System.Action<Vector3> warp)
        {
            Prompt=null;
            Point=null;
            if(Stage==Beat.Dormant)
            {
                Begin(Beat.Gallery);
                StartWatch();
                story.Roll(leaves[0].position);
                story.Say("We could hear the lift from our beds.");
                winch.Play();
            }
            if(Stage==Beat.Depart && opening<1)
            {
                opening=Mathf.MoveTowards(opening,1,dt*1.13f);
                flap.localRotation=Quaternion.AngleAxis(Mathf.SmoothStep(0,108,opening),Vector3.forward)*closed;
                secondBird.localPosition=birdRest-Vector3.up*(.147f*(1-opening));
            }
            timer+=dt;
            age+=dt;
            if(timer<1.5f)
            {
                float open=Mathf.SmoothStep(0,1.92f,timer/.92f);
                leaves[0].localPosition=Vector3.left*open;
                leaves[1].localPosition=Vector3.right*open;
            }
            if(fade>0)
            {
                float before=fade;
                fade=Mathf.Max(0,fade-dt);
                if(before>.52f && fade<=.52f)
                {
                    motor.ResetPose();
                    warp(new Vector3(-.274f,low+.03f,242.397f));
                    StartWatch();
                    grace=1;
                    story.Say("I could wait behind the screens.");
                }
                return true;
            }
            if(Stage==Beat.Gallery) return Gallery(pos,keys,standing,dt);
            if(keeper.gameObject.activeSelf)
            {
                var away=new Vector3(Lane,low,242.78f);
                keeper.Move(away,away,1.21f,dt,LanternKeeper.Motion.Rounds);
            }
            Drive(dt,Stage==Beat.Equalize || Stage==Beat.Rewind || Stage==Beat.Depart);
            if(hands.Busy)
            {
                if(Stage==Beat.Depart) age=0;
                return false;
            }
            switch(Stage)
            {
                case Beat.Brake: return Brake(pos,keys,standing);
                case Beat.Equalize:
                case Beat.Rewind:
                case Beat.Extend: return Balance(keys,dt);
                case Beat.Crossing:
                    if(pos.z>bag.position.z-.98f && Mathf.Abs(pos.y-farCar.position.y)<.23f)
                        return Reach(bag.position+new Vector3(.12f,.41f,-.318f),"Look inside 023's satchel",keys,standing,()=>{
                            secondBird.gameObject.SetActive(true);
                            story.Latch(bag.position);
                            story.Say("We packed for two.",5.4f);
                            foot=motor.transform.position;
                            transfer.enabled=farFloor.enabled=false;
                            Begin(Beat.Depart);
                        });
                    Prompt="Cross to the satchel";
                    break;
                case Beat.Depart: return Leave(dt);
                case Beat.Climb: return Ascend(dt);
                case Beat.Landing:
                    if(arrived)
                    {
                        if(pos.z>=exit.position.z)
                        {
                            Begin(Beat.Safe);
                            winch.Stop();
                        }
                    }
                    else if(pos.z<ladder.position.z-1.34f) Prompt="Move to the ladder";
                    else
                    {
                        Point=ladder.position+Vector3.up*.8f;
                        Prompt=standing?"Space    Climb the ladder":"Stand to climb";
                        if(standing && keys!=null && keys.spaceKey.wasPressedThisFrame)
                        {
                            foot=pos;
                            climbTime=2.02f+Vector3.Distance(foot,ladder.position);
                            ladderStop.enabled=false;
                            Begin(Beat.Climb);
                            return true;
                        }
                    }
                    break;
            }
            return false;
        }
    }
}
