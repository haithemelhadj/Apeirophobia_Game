using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The four ledges share one stairwell. A door taken alone winds back to the
    // last promise kept. Only the landings where a trail stops need a hand.
    public sealed class ClockworkLanding : MonoBehaviour
    {
        public enum Beat { Dormant, Crossing, Explore, Climb, Hold, Closing, Rewind, Exit, Safe }
        public Beat Stage { get; private set; }
        public int Level { get; private set; }
        public int Waits { get; private set; }
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public float Darkness { get; private set; }
        public float CloseUp { get; private set; }
        public Transform[] mechanisms, doors, trails;
        public GameObject[] barriers;
        public Light[] glow;
        public Transform bird;
        public Transform[] spills;
        public AudioClip[] ticks;
        public AudioSource spring;

        PromisePassage story;
        TheoMotor motor;
        TheoContact hands;
        Vector3 start;
        int destination, step, lastTick;
        bool transferred, success;
        float age, dial, phase, opened, strength, wind, startDial;
        const float Run=3.35f;

        public void Initialize(PromisePassage passage, TheoMotor movement, TheoContact contact)
        {
            story=passage;
            motor=movement;
            hands=contact;
        }

        // Markers are offsets from the bottom platform centre, in metres.
        Vector3 At(int level,float z,float x=0) =>
            transform.position+new Vector3(x,level*3.08f+.022f,z);
        static float Sign(int level) => level%2==0 ? 1 : -1;
        Vector3 Lip(int level) => At(level,Sign(level)*3.84f,-.562f);
        Vector3 Handle => doors[Level].position+new Vector3(.213f,.756f,-1.33f);
        bool WaitingHere => Waits<2 && Level==Waits*2;
        bool Last => Level==3 && Waits==2;
        void Begin(Beat state)
        {
            Stage=state;
            age=0;
            transferred=false;
        }

        public void Restore()
        {
            Begin(Beat.Dormant);
            step=Level=Waits=lastTick=0;
            dial=phase=wind=opened=strength=Darkness=CloseUp=0;
            Prompt=null;
            Point=null;
            success=false;
            spring.Stop();
            for(int i=0;i<4;i++)
            {
                barriers[i].SetActive(i==0);
                Swing(i,0);
                Trail(i,0);
            }
            bird.position=At(0,-1.26f,-1.01f);
            Clock(0);
            gameObject.SetActive(false);
        }

        internal Vector3 ResumeEntrance()
        {
            gameObject.SetActive(true);
            Arrive(0);
            Begin(Beat.Explore);
            return At(0,-4.91f,.26f);
        }

        void Trail(int floor,int length)
        {
            Transform path=trails[floor];
            for(int i=0;i<path.childCount;i++)
                path.GetChild(i).gameObject.SetActive(i<length);
        }

        void Swing(int i,float amount)
        {
            doors[i].rotation=Quaternion.Euler(0,90-60*amount,0);
            glow[i].intensity=1.43f+amount*6.4f;
            spills[i].localScale=new Vector3(4.02f,Mathf.Lerp(.14f,2.82f,amount),1);
            spills[i].position=At(i,Sign(i)*5.45f-.99f,-1.177f+spills[i].localScale.y*.5f)-Vector3.up*.019f;
        }

        void Clock(float dt)
        {
            if(Stage!=Beat.Rewind)
            {
                // The escapement stalls while the child is late.
                phase+=dt*(Stage==Beat.Hold && Level==2 && age>2 && age<3.52f ? .08f : 1);
                dial=Mathf.MoveTowards(dial,wind,dt*62);
                int tick=Mathf.FloorToInt(phase/.91f);
                if(tick!=lastTick && ticks.Length>0)
                {
                    spring.pitch=.78f+.045f*(tick%3);
                    spring.PlayOneShot(ticks[tick%ticks.Length],Stage==Beat.Hold?.044f:.115f);
                }
                lastTick=tick;
            }
            float angle=dial+Mathf.Sin(phase*3.45f)*.48f;
            Turn(0,-58+angle/12);
            Turn(1,56+angle);
            Turn(2,9.6f*Mathf.Cos(phase*Mathf.PI/.91f));
            Turn(3,angle*.56f+phase*2);
            Turn(4,9-(angle*.56f+phase*2)*1.6f);
        }

        void Turn(int i,float degrees) =>
            mechanisms[i].rotation=Quaternion.AngleAxis(degrees,Vector3.right)*Quaternion.Euler(0,90,0);

        void Arrive(int level)
        {
            Level=level;
            barriers[Level].SetActive(true);
            if(WaitingHere)
            {
                Trail(level,2);
                story.Knock(At(level,level==0?.34f:3.35f),0);
            }
            if(level==1 && Waits>=1) Trail(1,trails[1].childCount);
            if(Last) Swing(3,1);
        }

        bool Threshold(float dt,System.Action<Vector3> warp)
        {
            bool loop=Stage==Beat.Rewind;
            float duration=loop?2.75f:1.36f;
            float t=age/duration;
            if(loop)
            {
                dial=Mathf.Lerp(startDial,wind,Mathf.SmoothStep(0,1,t/.69f));
                if(!transferred) Swing(Level,Mathf.SmoothStep(0,.83f,t*3));
            }
            Darkness=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.6f,t))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,t)));
            if(!transferred && t>=.61f)
            {
                transferred=true;
                gameObject.SetActive(true);
                barriers[Level].SetActive(false);
                Swing(Level,0);
                int floor=Waits==0?0:Waits==1?1:3;
                motor.ResetPose();
                warp(floor==0 ? At(0,-4.91f,.26f) : Lip(floor));
                Arrive(floor);
                story.Latch(doors[floor].position);
            }
            if(t>=1)
            {
                Darkness=0;
                Begin(Beat.Explore);
                if(loop) story.Say(Waits==0?"I went on without you.":"Where did the prints stop?");
            }
            return true;
        }

        void Climb(int next,Vector3 position)
        {
            start=position;
            destination=next;
            barriers[Level].SetActive(false);
            Begin(Beat.Climb);
        }

        void Travel(float dt)
        {
            float t=Mathf.Clamp01(age/5.94f);
            float sign=Sign(Level);
            var a=At(Level,sign*Run,-1.48f);
            var b=At(destination,-sign*Run,-1.48f);
            Vector3 mark=Vector3.Lerp(a,b,Mathf.InverseLerp(.213f,.9f,t));
            if(t<.213f) mark=Vector3.Lerp(start,a,Mathf.SmoothStep(0,1,t/.213f));
            if(t>.9f) mark=Vector3.Lerp(b,Lip(destination),Mathf.SmoothStep(0,1,(t-.9f)*10));
            motor.FollowContact(mark,sign>0?180:0,dt,true);
            if(t>=1)
            {
                Arrive(destination);
                Begin(Beat.Explore);
            }
        }

        void Brace(bool hold,float dt)
        {
            if(Stage==Beat.Hold && !hold)
            {
                if(!success) story.Say("The steps stopped.");
                Begin(Beat.Closing);
            }
            bool closing=Stage==Beat.Closing;
            strength=Mathf.MoveTowards(strength,closing?0:1,dt*2);
            if(closing || age>.55f) opened=Mathf.MoveTowards(opened,closing?0:1,dt*1.32f);
            Swing(Level,opened);
            Quaternion turn=Quaternion.Euler(0,-60*opened,0);
            var anchor=doors[Level].position+turn*new Vector3(.154f,.739f,-1.4f);
            var mark=anchor+new Vector3(.368f*(1-opened),0,-.38f*opened-.06f);
            mark.y=At(Level,0).y;
            hands.BraceDoor(mark,anchor,-89*(1-opened),strength,opened,age,dt);
            if(closing)
            {
                if(opened>0 || strength>0)return;
                hands.ReleaseDoor();
                story.Latch(doors[Level].position);
                if(!success) Trail(Level,2);
                Begin(Beat.Explore);
                return;
            }
            if(success)
            {
                Prompt="Release F";
                return;
            }
            Prompt="Hold F    Wait";
            // Upstairs a familiar double knock interrupts the walk. The last
            // footprints only arrive once the pendulum starts moving again.
            if(Level==2 && age>=2 && step==4)
            {
                story.Knock(doors[Level].position,0);
                step++;
            }
            if(Level==2 && age>=2+PaperSignal.KnockInterval && step==5)
            {
                story.Knock(doors[Level].position,1);
                step++;
            }
            var path=trails[Level];
            int index=step-(Level==2 && step>=6 ? 2:0);
            if(Level==2 && step>=4 && step<6)return;
            float due=1.24f+(index-2)*.414f+(Level==2 && index>=4 ? 2.08f:0);
            if(age<due)return;
            if(index<path.childCount)
            {
                Transform print=path.GetChild(index);
                print.gameObject.SetActive(true);
                story.ChildStep(print.position,index,false,.46f);
                step++;
                return;
            }
            if(age<due+.34f)return;
            success=true;
            Waits++;
            wind+=120;
            story.ChildStep(doors[Level].position,index,false,.27f);
            story.Say(Waits==1?"You always took the stairs two at a time.":"This time I waited.");
            bird.position=At(Waits==1?2:3,Sign(Waits==1?2:3)*4.52f,-.98f);
            if(Waits==2) Swing(3,1);
        }

        void Leave()
        {
            story.Roll(doors[Level].position);
            if(Last)
            {
                start=motor.transform.position;
                Begin(Beat.Exit);
                return;
            }
            startDial=dial;
            wind=startDial-120;
            Begin(Beat.Rewind);
        }

        public bool Tick(Vector3 pos,Keyboard keys,bool standing,float dt,System.Action<Vector3> warp)
        {
            Prompt=null;
            Point=null;
            if(Stage==Beat.Dormant)
            {
                if(hands.Busy)return true;
                Begin(Beat.Crossing);
            }
            age+=dt;
            CloseUp=Mathf.MoveTowards(CloseUp,Stage==Beat.Hold?1:0,dt*.81f);
            Clock(dt);
            bool held=keys!=null && keys.fKey.isPressed;
            switch(Stage)
            {
                case Beat.Crossing:
                case Beat.Rewind: return Threshold(dt,warp);
                case Beat.Climb: Travel(dt);return true;
                case Beat.Hold:
                case Beat.Closing: Brace(held,dt);return true;
                case Beat.Exit:
                    // Step past the hinge before the chapter end card appears.
                    var jamb=At(3,-5.75f,-1.14f);
                    Swing(3,1+Mathf.Min(.42f,age*.61f));
                    motor.FollowContact(Vector3.Lerp(start,jamb,Mathf.SmoothStep(0,1,age/1.42f)),-90,dt,true);
                    if(age<1.58f)return true;
                    spring.Stop();
                    Begin(Beat.Safe);
                    return false;
                case Beat.Safe:return false;
            }
            if(hands.Busy)return false;
            float along=(pos.z-transform.position.z)*Sign(Level);
            bool use=keys!=null && keys.eKey.wasPressedThisFrame;
            if(along>=4.62f && along<6.62f)
            {
                Point=Handle;
                if(Level<Waits*2 && Level%2==0)
                {
                    Prompt="Follow the bird upstairs";
                    return false;
                }
                Prompt=Last?"E    Through together":"E    Go through     Hold F    Wait";
                if(!standing){ Prompt="Stand to reach";return false; }
                if(held && !Last)
                {
                    if(!WaitingHere)
                    {
                        Prompt=Level==1?"The tracks turn back at the stairs":"Find where the prints stop";
                        return false;
                    }
                    step=2;
                    success=false;
                    story.Roll(Handle,.16f);
                    Begin(Beat.Hold);
                    return true;
                }
                if(use)
                {
                    if(Last) Leave();
                    else hands.StartReach(Handle,Leave,careful:true);
                    return true;
                }
                return false;
            }
            if(along>=6.62f) { Prompt="Come closer to the handle";return false; }
            if(along>=2.68f)
            {
                if(Level==0 && Waits==0)
                {
                    Prompt="The prints lead to the door";
                    return false;
                }
                Prompt=Level==3?"E    Descend":Level==0?"Space    Climb":"Space    Climb    E    Descend";
                if(standing && Level>0 && use) Climb(Level-1,pos);
                else if(standing && Level<3 && keys!=null && keys.spaceKey.wasPressedThisFrame)
                    Climb(Level+1,pos);
                return Stage==Beat.Climb;
            }
            if(Level==0 && Waits==0) Prompt="Follow the wet footprints";
            return false;
        }
    }
}
