using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The rail bed locks the pressure bypass when the load reaches the stop.
    public sealed class BankedFire : MonoBehaviour
    {
        public Transform[] doors, wheels, clouds;
        public Transform valve, dial, wagon, catchPlate, gate, crawl, signalPipe, exit;
        public Transform[] screens;
        public Light embers, pilot;
        public AudioSource fire, hiss;
        public LanternKeeper keeper;
        public enum Beat { Cold, Brake, Free, Loaded, Open, Crossing, Safe }
        public Beat Stage { get; private set; }
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public float Darkness => Mathf.Clamp01(1-Mathf.Abs(fade-.46f)/.46f);
        public float Exposure { get; private set; }
        public float Steam { get; private set; }

        PromisePassage link;
        TheoGait gait;
        TheoMotor motor;
        TheoContact hands;
        Vector3 parked, plate, barred;
        float turn, shift, force, open, flame, rattle, cycle, fade, alarm, listen, reply, hint, lastHeard;
        bool touched, returning, rolling, warned;
        int knocks;
        float Dock => plate.z;
        float Mouth => signalPipe.position.z;
        const float PatrolX = -2.28f;
        float Route => Mouth+3.65f;

        public void Initialize(PromisePassage room, TheoGait pose, TheoMotor movement, TheoContact contact)
        {
            link=room;
            gait=pose;
            hands=contact;
            motor=movement;
            parked=wagon.position;
            plate=catchPlate.position;
            barred=gate.position;
            gait.Foley.Planted+=Hear;
        }

        void OnDestroy()
        {
            if (gait && gait.Foley) gait.Foley.Planted-=Hear;
        }

        public void Restore()
        {
            Stage=Beat.Cold;
            turn=shift=force=open=flame=rattle=cycle=fade=alarm=listen=reply=hint=lastHeard=0;
            touched=returning=rolling=warned=false;
            knocks=0;
            Steam=Exposure=0;
            fire.Stop();
            hiss.Stop();
            keeper.gameObject.SetActive(false);
            wagon.position=parked;
            foreach(var wheel in wheels) wheel.localRotation=Quaternion.Euler(0,wheel.localPosition.x>0 ? 90 : 270,0);
            gate.position=barred;
            catchPlate.position=plate;
            Prompt=null;
            Point=null;
            Doors();
            Pose();
            foreach (var cloud in clouds) cloud.localScale=Vector3.zero;
        }

        void Doors()
        {
            float distance=Mathf.SmoothStep(0,1.93f,open);
            doors[0].localPosition=Vector3.left*distance;
            doors[1].localPosition=Vector3.right*distance;
        }

        void Pose()
        {
            valve.rotation=Quaternion.Euler(0,90,turn*245);
            dial.rotation=Quaternion.Euler(0,90,154-turn*128+Mathf.Sin(flame*7)*turn*2.7f);
            embers.intensity=3.66f+.32f*Mathf.Sin(flame*7)+.33f*Mathf.Sin(flame*11.38f);
            pilot.intensity=.2f+turn*1.47f;
            gate.position=barred+Vector3.up*(3.72f*Mathf.SmoothStep(0,1,shift));
        }

        void TurnValve()
        {
            bool charged=Stage==Beat.Loaded;
            Stage=charged ? Beat.Open : Beat.Free;
            link.Latch(valve.position);
            hint=0;
            if (charged)
            {
                link.Roll(barred,.53f);
                link.Say("You held it open for me.");
                cycle=0;
            }
            else link.Say("The brake came loose.",2.6f);
        }

        bool Push(Vector3 pos, bool press, float dt)
        {
            var mark=wagon.position-Vector3.forward*1.13f;
            mark.y=pos.y;
            if (!press)
            {
                if (rolling) hands.ReleaseDoor();
                rolling=false;
                force=0;
                return false;
            }
            rolling=true;
            force=Mathf.MoveTowards(force,1,dt*3.4f);
            if (force>.98f && Vector3.Distance(pos,mark)<.1f)
            {
                float distance=Mathf.Min(Dock-wagon.position.z,dt*.66f);
                wagon.position+=Vector3.forward*distance;
                mark.z+=distance;
                rattle-=distance;
                if (rattle<=0)
                {
                    link.Roll(wagon.position,.29f);
                    rattle=.88f;
                }
                foreach(var wheel in wheels) wheel.Rotate(Vector3.right,distance*57.296f/.176f,Space.World);
            }
            float travel=wagon.position.z-parked.z;
            var grip=wagon.position-Vector3.forward*.892f+Vector3.up*.66f;
            hands.BraceDoor(mark,grip,0,force,Mathf.PingPong(travel*2.32f,1),0,dt);
            if (wagon.position.z>=Dock-.001f)
            {
                Stage=Beat.Loaded;
                catchPlate.position=plate-Vector3.up*.027f;
                link.Latch(plate,.73f);
                link.Say("The wheel. I can turn it back now.",3.35f);
                hint=force=0;
                rolling=false;
                hands.ReleaseDoor();
            }
            return true;
        }

        void Hear(TheoFoley.Contact foot)
        {
            if (Stage!=Beat.Crossing || foot.sneaking || Steam>.46f || fade>0) return;
            float z=motor.transform.position.z;
            if (z<Mouth+.22f || z>Route+3.74f) return;
            lastHeard=z;
            listen=foot.running ? 3 : 1.52f;
            alarm+=foot.running ? .72f : .17f;
        }

        void PatrolStart()
        {
            keeper.ResetRoute(new Vector3(PatrolX,0,Route),true,laneCentre:PatrolX);
            returning=true;
            alarm=listen=Exposure=0;
            cycle=0;
        }

        void Patrol(Vector3 pos, float dt)
        {
            listen=Mathf.Max(0,listen-dt);
            float goal=listen>0 ? Mathf.Clamp(lastHeard,Route-3.39f,Route+2.06f) :
                Route+(returning ? -3.39f : 2.06f);
            float range=Mathf.Abs(goal-keeper.Position.z);
            if (range<.18f && listen<=0) returning=!returning;
            var at=new Vector3(PatrolX,0,goal);
            bool searching=listen>0 && range<.25f;
            keeper.Move(at,searching ? pos : at,searching ? 0 : listen>0 ? 1.55f : .84f,dt,
                searching ? LanternKeeper.Motion.Inspect : LanternKeeper.Motion.Listen);
            keeper.glow.range=2.94f;
            bool low=motor.CrouchAmount>.68f;
            bool cover=false;
            foreach (var screen in screens)
                if (Mathf.Abs(screen.position.z-pos.z)<screen.localScale.z*.5f+.07f) cover=true;
            bool watching=pos.z>Mouth+.38f && pos.z<Route+3.54f;
            float difference=pos.z-keeper.Position.z;
            bool facing=difference*keeper.Forward.z>0 || searching;
            bool close=Mathf.Abs(difference)<(facing ? low ? 1.45f : 2.22f : .64f);
            bool seen=watching && close && !(low && cover) && Steam<.48f;
            alarm=Mathf.Clamp(alarm+dt*(seen ? low ? .82f : 1.52f : -.94f),0,1.2f);
            Exposure=alarm;
            if (alarm>.41f && !warned)
            {
                gait.HearSound(keeper.Position,8,.72f,scripted:true);
                warned=true;
            }
            if (alarm<.12f) warned=false;
            if (alarm>=1)
            {
                link.Thud(keeper.Position,.91f);
                fade=.92f;
            }
            if (pos.z>=exit.position.z && fade<=0)
            {
                Stage=Beat.Safe;
                fire.Stop();
                hiss.Stop();
            }
        }

        void Vent(float dt)
        {
            cycle=Mathf.Repeat(cycle+dt,7.2f);
            bool vent=cycle>3.16f && cycle<6.88f;
            Steam=Mathf.MoveTowards(Steam,vent ? 1 : 0,dt*3.46f);
            foreach(var cloud in clouds)
            {
                cloud.localScale=new Vector3(3.62f*Steam,3.84f*Steam,1);
                Vector3 basePoint=cloud.position;
                basePoint.y=1.87f*Steam;
                cloud.position=basePoint;
            }
            hiss.volume=.29f*Steam;
        }

        public bool Tick(Vector3 pos, Keyboard keys, bool standing, float dt, System.Action<Vector3> warp)
        {
            Prompt=null;
            Point=null;
            if (Stage==Beat.Cold)
            {
                Stage=Beat.Brake;
                link.Roll(doors[0].position);
                fire.Play();
                hiss.volume=0;
                hiss.Play();
            }
            flame+=dt;
            hint+=dt;
            if (open<1)
            {
                open=Mathf.Min(1,open+dt*1.42f);
                Doors();
            }
            if (fade>0)
            {
                float before=fade;
                fade=Mathf.Max(0,fade-dt);
                if (before>.46f && fade<=.46f)
                {
                    motor.ResetPose();
                    warp(new Vector3(.46f,.02f,Mouth-.48f));
                    PatrolStart();
                    link.Say("He can’t hear me through the steam.");
                }
                return true;
            }
            float pressure=Stage==Beat.Free || Stage==Beat.Loaded ? 1 : 0;
            turn=Mathf.MoveTowards(turn,pressure,dt*1.26f);
            if (Stage==Beat.Open || Stage==Beat.Crossing)
            {
                shift=Mathf.MoveTowards(shift,1,dt*.72f);
                Vent(dt);
            }
            else hiss.volume=.17f*turn;
            hiss.transform.position = Stage==Beat.Open || Stage==Beat.Crossing
                ? new Vector3(-.48f,1.2f,Route) : valve.position;
            Pose();
            if (Stage==Beat.Crossing)
            {
                Patrol(pos,dt);
                reply+=dt;
                if (knocks==0 && reply>.44f)
                {
                    link.Knock(signalPipe.position,0);
                    knocks++;
                }
                if (knocks==1 && reply>1.77f)
                {
                    link.Knock(signalPipe.position+Vector3.forward*1.2f,1);
                    knocks++;
                    link.Say("That pipe doesn’t go anywhere.");
                }
                if (pos.z>Mouth-.74f && pos.z<Route+3.3f)
                    Prompt=Exposure>.38f ? "C    Hide below the iron plates" :
                        Steam>.48f ? "Move with the steam" : "C    Stay low behind the plates";
            }
            else if (Stage==Beat.Open && pos.z>Mouth-1.48f)
            {
                Stage=Beat.Crossing;
                PatrolStart();
            }
            if (Stage==Beat.Crossing || Stage==Beat.Open)
            {
                if (Mathf.Abs(pos.z-crawl.position.z)<.97f) Prompt="C    Crawl under the pipe";
                else if (pos.z>Dock-1.64f && pos.z<Dock+.38f && pos.x<.41f)
                    Prompt="Step around the cart";
                return false;
            }
            float gap=wagon.position.z-pos.z;
            bool aligned=Mathf.Abs(pos.z-valve.position.z)<.84f;
            bool nearValve=aligned && pos.x<valve.position.x+1.67f;
            bool atGrip=gap>.61f && gap<1.76f && Mathf.Abs(pos.x-wagon.position.x)<.91f;
            if (!touched && gap<3.27f)
            {
                touched=true;
                link.Say("Our hands used to fit there.");
            }
            if (Stage==Beat.Free && (rolling || atGrip))
            {
                Point=wagon.position+new Vector3(0,.66f,-.896f);
                Prompt=standing ? "Hold F    Push the coal cart" : "Stand to push";
                return Push(pos,standing && keys!=null && keys.fKey.isPressed,dt);
            }
            if (nearValve && Stage!=Beat.Free && !hands.Busy)
            {
                Point=valve.position;
                Prompt=!standing ? "Stand to reach" : Stage==Beat.Brake ?
                    "E    Release the brake" : "E    Send steam to the gate";
                if (standing && keys!=null && keys.eKey.wasPressedThisFrame)
                {
                    hands.StartReach(valve.position,TurnValve,careful:true);
                    return true;
                }
            }
            else if (!hands.Busy && pos.z>valve.position.z-1.86f)
            {
                if (aligned && !nearValve && Stage!=Beat.Free) Prompt="Move closer to the red wheel";
                else if (Stage==Beat.Loaded) Prompt="Return to the red wheel";
                else if (Stage==Beat.Brake && (atGrip || hint>9)) Prompt="The red wheel controls the brake";
                else if (Stage==Beat.Free && hint>5) Prompt="Push from the handle end";
            }
            return false;
        }
    }
}
