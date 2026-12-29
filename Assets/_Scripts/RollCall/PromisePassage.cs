using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The archive, the two sides of the fire door and the next corridor share one floor.
    public sealed class PromisePassage : MonoBehaviour
    {
        public Transform[] entrance, doors;
        public BoxCollider archiveStop, stop;
        public Light[] lamps;
        public Renderer[] bulbs, nearSide, rays;
        public Light gap;
        public AudioSource hinge, reply, steps, weight;
        public AudioClip runner, catchClip, knock, hollow;
        public AudioClip[] boots;
        public RememberedHall hall;
        public BankedFire boiler;
        public DrownedPump pumps;
        public EmptyLift lift;
        public ListeningWall wall;
        public ClockworkLanding landing;
        public enum Beat { Archive, Approach, Holding, Passed, Flight, Hall }
        public Beat Stage { get; private set; }
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public string Thought => timeLeft>0 ? words : null;
        public float Tension { get; private set; }
        public float CloseUp { get; private set; }
        public bool Complete => Stage==Beat.Hall && landing.Stage==ClockworkLanding.Beat.Safe;
        public float Darkness => Stage==Beat.Hall ? Mathf.Max(hall.Darkness,Mathf.Max(boiler.Darkness,Mathf.Max(pumps.Darkness,Mathf.Max(lift.Darkness,Mathf.Max(wall.Darkness,landing.Darkness))))) : Mathf.Max(0,1-Mathf.Abs(fade-.45f)/.45f);
        public bool AtDoor => Stage==Beat.Holding || Stage==Beat.Passed;
        float Door => stop.transform.position.z;
        float Arch => archiveStop.transform.position.z;
        float Far => hall.threshold.position.z;
        float entranceOpen, open, age, timeLeft, chase, nextStep, fade, force;
        int step, knocks, heavy, lastDark;
        bool backing, crossed, shutting;
        float[] power;
        string words;
        TheoGait gait;
        TheoContact hands;
        TheoMotor motor;

        public void Initialize(TheoGait pose,TheoContact contact,TheoMotor movement)
        {
            gait=pose;
            hands=contact;
            motor=movement;
            power=new float[lamps.Length];
            for (int i=0;i<lamps.Length;i++) power[i]=lamps[i].intensity;
            hall.Initialize(this,contact,pose);
            boiler.Initialize(this,pose,movement,contact);
            pumps.Initialize(this,movement,pose,contact);
            lift.Initialize(this,movement,pose,contact);
            wall.Initialize(this,movement,contact);
            landing.Initialize(this,movement,contact);
        }

        public void View(bool side)
        {
            foreach (var part in nearSide) part.forceRenderingOff=side;
            foreach (var part in rays) part.forceRenderingOff=!side;
            DoorView(side);
        }

        void DoorView(bool side)
        {
            hall.leaves[1].GetComponent<Renderer>().forceRenderingOff=side;
            entrance[1].GetComponent<Renderer>().forceRenderingOff=side && !archiveStop.enabled;
            doors[1].GetComponent<Renderer>().forceRenderingOff=side && open>.04f;
        }

        DemoRoom firstRoom;

        internal Vector3 ResumeAt(DemoRoom entry)
        {
            firstRoom=entry;
            if(entry==DemoRoom.Promise) return new Vector3(0,.02f,Arch-.76f);
            Stage=Beat.Hall;
            entranceOpen=1;
            MoveArchive();
            switch(entry)
            {
                case DemoRoom.Hall:
                    hall.Enter();
                    return new Vector3(0,.02f,Far+.08f);
                case DemoRoom.Fire:
                    hall.diningGate.localPosition=Vector3.up*4.2f;
                    return new Vector3(0,.02f,hall.exit.position.z+.06f);
                case DemoRoom.Pump:
                    return new Vector3(0,.02f,boiler.exit.position.z+.06f);
                case DemoRoom.Lift:
                    pumps.deck.enabled=pumps.deckLeft.enabled=true;
                    pumps.gate.position+=Vector3.up*3.21f;
                    return pumps.exit.position+Vector3.up*.022f;
                case DemoRoom.Wall:
                    lift.top.enabled=lift.topStop.enabled=true;
                    return lift.exit.position+Vector3.up*.022f;
                default:
                    return landing.ResumeEntrance();
            }
        }

        public void ResetPassage()
        {
            firstRoom=DemoRoom.Dorm;
            Stage=Beat.Archive;
            timeLeft=age=open=entranceOpen=force=Tension=CloseUp=fade=0;
            step=knocks=heavy=0;
            backing=crossed=shutting=false;
            Prompt=null;
            Point=null;
            archiveStop.enabled=stop.enabled=true;
            foreach (var source in new[]{hinge,reply,steps,weight}) source.Stop();
            MoveArchive();
            Swing();
            RestoreLights();
            hall.ResetHall();
            boiler.Restore();
            pumps.ResetRoom();
            lift.Restore();
            wall.Restore();
            landing.Restore();
        }

        void RestoreLights()
        {
            lastDark=0;
            for(int i=0;i<lamps.Length;i++)
            {
                lamps[i].intensity=power[i];
                bulbs[i].enabled=true;
            }
        }

        void MoveArchive()
        {
            float offset=1.84f*Mathf.SmoothStep(0,1,entranceOpen);
            for(int i=0;i<2;i++) entrance[i].position=new Vector3(i==0?-offset:offset,0,Arch);
            archiveStop.enabled=entranceOpen<.86f;
        }

        void Swing()
        {
            for(int i=0;i<2;i++)
            {
                float sign=i==0?-1:1;
                var turn=Quaternion.Euler(0,sign*open*72,0);
                var jamb=new Vector3(sign*1.75f,0,Door);
                doors[i].SetPositionAndRotation(jamb+turn*Vector3.left*(sign*1.75f),
                    turn*Quaternion.Euler(0,-90,0));
            }
            gap.intensity=.12f+open*2.3f;
        }

        public void Say(string line,float duration=3.4f)
        {
            words=line;
            timeLeft=duration;
        }

        static void Sound(AudioSource source,Vector3 at,AudioClip clip,float level,float pitch=1)
        {
            source.transform.position=at;
            source.pitch=pitch;
            source.PlayOneShot(clip,level);
        }

        public void ChildStep(Vector3 at,int index,bool fast=false,float level=.37f)
        {
            var bank=fast ? gait.Foley.run : gait.Foley.walk;
            Sound(steps,at,bank[(index*5+index/2)%bank.Length],level,index%2==0?1.03f:.97f);
        }

        public void Thud(Vector3 at,float amount)
        {
            Sound(weight,at,boots[(heavy*3+heavy/2)%boots.Length],amount,.84f+.026f*(heavy%4));
            heavy++;
        }

        public void Knock(Vector3 at,int index)
        {
            Sound(reply,at,index==0 ? knock : hollow,index==0?.45f:.33f,index==0?1:.96f);
            gait.HearSound(at,9,.45f,scripted:true);
        }

        public void Latch(Vector3 at,float level=.52f) => Sound(hinge,at,catchClip,level,.84f);
        public void Roll(Vector3 at,float level=.28f) => Sound(hinge,at,runner,level,.82f);

        bool Brace(Vector3 pos,bool holding,float dt)
        {
            if (!holding && Stage==Beat.Holding) backing=true;
            if (Stage==Beat.Passed && !holding)
            {
                ChildStep(new Vector3(.14f,0,Door+2.3f),10,false,.22f);
                Stage=Beat.Flight;
                hands.ReleaseDoor();
                BeginFlight();
                return false;
            }
            force=Mathf.MoveTowards(force,backing?0:1,dt*(backing?2.6f:2.2f));
            if (backing || force>=.99f)
                open=Mathf.MoveTowards(open,backing?0:1,dt*(backing?1.32f:.78f));
            Swing();
            // Push on the inner leaf about an arm's length in from its hinge.
            float angle=open*72;
            Quaternion turn=Quaternion.Euler(0,-angle,0);
            Vector3 anchor=new Vector3(-1.75f,.69f,Door)+turn*new Vector3(.86f,0,-.19f);
            Vector3 mark=anchor-turn*Vector3.forward*.34f;
            mark.y=pos.y;
            hands.BraceDoor(mark,anchor,-angle,force,open,age,dt);
            if (backing)
            {
                if (open<=0 && force<=0)
                {
                    hands.ReleaseDoor();
                    Stage=Beat.Approach;
                    stop.enabled=true;
                    Latch(stop.transform.position);
                    Say("I let go too soon.");
                    backing=false;
                }
                return true;
            }
            Prompt="Hold F    Push";
            if (open<1) return true;
            age+=dt;
            Prompt="Hold F    Wait";
            if (knocks<2 && age>=.28f+knocks*PaperSignal.KnockInterval)
            {
                Knock(new Vector3(.54f,.82f,Door-3),knocks++);
                if (knocks==1) Say("“You said you’d wait for me.”",3.8f);
            }
            if (step<10 && age>=nextStep)
            {
                float t=step/9f;
                ChildStep(new Vector3(.12f,.08f,Door-4.5f+6*t),step,false,.13f+.36f*t);
                nextStep+=.45f-.18f*t;
                step++;
            }
            if (!crossed && step>=8)
            {
                crossed=true;
                gait.BrushScarf();
                gait.Foley.Cloth(.69f);
                Stage=Beat.Passed;
                Say("I waited.",2.35f);
            }
            if (Stage==Beat.Passed)
            {
                Prompt="Release F    Let go";
                if (age>5.25f+heavy*.84f && heavy<4) Thud(new Vector3(0,0,Door-6),.56f);
            }
            return true;
        }

        void BeginFlight()
        {
            age=0;
            chase=Door-6;
            nextStep=.4f;
            shutting=false;
            stop.enabled=false;
            Prompt="Shift    Run";
        }

        void Flight(Vector3 pos,float dt)
        {
            age+=dt;
            if (pos.z>Door+2.28f) shutting=true;
            if (shutting)
            {
                open=Mathf.MoveTowards(open,0,dt*1.56f);
                Swing();
                if (open<=0 && !stop.enabled)
                {
                    stop.enabled=true;
                    Latch(stop.transform.position,.74f);
                }
            }
            if (pos.z>=Far)
            {
                Stage=Beat.Hall;
                hall.Enter();
                return;
            }
            Prompt=age<3.8f ? "Shift    Run" : null;
            chase+=dt*1.84f;
            if (age>=nextStep)
            {
                Thud(new Vector3(.09f,0,chase),Mathf.Lerp(.69f,.24f,Mathf.InverseLerp(0,11,pos.z-chase)));
                nextStep+=.62f-.1f*Mathf.Clamp01(age/10);
            }
            while(lastDark<lamps.Length && lamps[lastDark].transform.position.z<chase+1.7f)
            {
                bulbs[lastDark].enabled=false;
                lamps[lastDark].intensity=0;
                lastDark++;
            }
            if (chase>pos.z-.54f) fade=.9f;
        }

        // Input remains on the normal motor except while physically bracing the leaf.
        public bool Tick(Vector3 pos,bool clear,Keyboard keys,bool standing,bool side,float dt,System.Action<Vector3> warp)
        {
            Prompt=null;
            Point=null;
            timeLeft-=dt;
            if (Stage==Beat.Archive)
            {
                if (!clear || pos.z<Arch-1.21f) return false;
                Stage=Beat.Approach;
                Roll(archiveStop.transform.position);
                open=.55f;
            }
            if (entranceOpen<1)
            {
                entranceOpen=Mathf.Min(1,entranceOpen+dt*.71f);
                MoveArchive();
            }
            CloseUp=Mathf.MoveTowards(CloseUp,AtDoor?1:hall.Listen,dt*1.45f);
            float pressure=Stage==Beat.Flight?1:Stage==Beat.Hall?hall.Pressure:0;
            Tension=Mathf.MoveTowards(Tension,pressure,dt*.84f);
            DoorView(side);
            if (fade>0)
            {
                float before=fade;
                fade=Mathf.Max(0,fade-dt);
                if (before>.45f && fade<=.45f)
                {
                    RestoreLights();
                    BeginFlight();
                    open=0;
                    Swing();
                    shutting=stop.enabled=true;
                    motor.ResetPose();
                    warp(new Vector3(0,.02f,Door+2.38f));
                }
                return true;
            }
            if (Stage==Beat.Hall)
            {
                if (firstRoom>=DemoRoom.Fire || hall.Complete)
                {
                    if (firstRoom>=DemoRoom.Pump || boiler.Stage==BankedFire.Beat.Safe)
                    {
                        if(firstRoom>=DemoRoom.Lift || pumps.Complete)
                        {
                            if(firstRoom>=DemoRoom.Wall || lift.Stage==EmptyLift.Beat.Safe)
                            {
                                if(firstRoom>=DemoRoom.Tower || wall.Stage==ListeningWall.Beat.Safe)
                                {
                                    bool crossing=landing.Tick(pos,keys,standing,dt,warp);
                                    Prompt=landing.Prompt;
                                    Point=landing.Point;
                                    return crossing;
                                }
                                bool climbingWall=wall.Tick(pos,keys,standing,dt,warp);
                                Prompt=wall.Prompt;
                                Point=wall.Point;
                                return climbingWall;
                            }
                            bool riding=lift.Tick(pos,keys,standing,dt,warp);
                            Prompt=lift.Prompt;
                            Point=lift.Point;
                            return riding;
                        }
                        bool climbing=pumps.Tick(pos,keys,standing,dt,warp);
                        Prompt=pumps.Prompt;
                        Point=pumps.Point;
                        return climbing;
                    }
                    bool braced=boiler.Tick(pos,keys,standing,dt,warp);
                    Prompt=boiler.Prompt;
                    Point=boiler.Point;
                    return braced;
                }
                bool blocked=hall.Tick(pos,keys,standing,dt,warp,motor);
                Prompt=hall.Prompt;
                Point=hall.Point;
                return blocked;
            }
            if (Stage==Beat.Flight)
            {
                Flight(pos,dt);
                return false;
            }
            bool hold=keys!=null && keys.fKey.isPressed;
            if (AtDoor) return Brace(pos,hold,dt);
            if (pos.z>Door-6)
            {
                if (!shutting)
                {
                    shutting=true;
                    Roll(stop.transform.position,.18f);
                }
                float old=open;
                open=Mathf.Max(0,open-dt*.145f);
                if (old>0 && open<=0) Latch(stop.transform.position,.3f);
            }
            Swing();
            if (pos.z<Door-1.94f) return false;
            Point=new Vector3(-.88f,.78f,Door);
            if (Mathf.Abs(pos.x+.89f)>.68f || pos.z<Door-1.29f)
                Prompt="Move to the brass plate";
            else if (!standing) Prompt="Stand to push";
            else
            {
                Prompt="Hold F    Push the door";
                if (hold)
                {
                    Stage=Beat.Holding;
                    age=step=knocks=heavy=0;
                    nextStep=2.08f;
                    force=0;
                    stop.enabled=false;
                    Roll(stop.transform.position);
                    return true;
                }
            }
            return false;
        }
    }
}
