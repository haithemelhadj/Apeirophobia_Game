using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    public sealed class RememberedHall : MonoBehaviour
    {
        public Transform threshold, scratched, bench, table, exit, diningGate;
        public GameObject[] prints;
        public Transform[] leaves, boards, chairs;
        public BoxCollider obstacle, trolley, barrier, returnStop;
        public Transform dish, place, spareChair, spoon, highBack, hand;
        public Light serving, overhead;
        public Renderer silhouette, floorLight;
        MaterialPropertyBlock shadow;
        static readonly int Rise=Shader.PropertyToID("_Rise");
        public AudioSource china;
        public AudioClip clink, drag;
        public enum Beat { Quiet, Trail, Knocking, Breaking, Supper, Carrying, Set, Seated, Flee, Safe }
        public Beat Stage { get; private set; }
        public bool Complete => Stage==Beat.Safe;
        public float Darkness => Mathf.Max(0,1-Mathf.Abs(fade-.45f)/.45f);
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public float Pressure => Stage==Beat.Flee || Stage==Beat.Breaking ? 1 : 0;

        PromisePassage passage;
        TheoContact hands;
        TheoGait gait;
        Vector3 home, parked, spoonRest, backRest;
        Quaternion spoonRotation;
        Vector3[] rest, level;
        float age, tick, noise, clock, fade, front, next;
        int shoe, falling, knocks;
        bool spooked, shut, heard;
        public float Listen => Stage==Beat.Knocking ? Ease(age,0,.85f)*(1-Ease(age,2,3.2f)) : 0;
        float EndZ => level[level.Length-1].z+.5f;
        float TableZ => place.position.z;
        static float Ease(float time,float start,float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,time));

        public void Initialize(PromisePassage parent,TheoContact contact,TheoGait pose)
        {
            shadow=new MaterialPropertyBlock();
            passage=parent;
            hands=contact;
            gait=pose;
            home=dish.position;
            parked=trolley.transform.position;
            spoonRest=spoon.position;
            spoonRotation=spoon.rotation;
            backRest=highBack.position;
            rest=System.Array.ConvertAll(chairs,t=>t.position);
            level=System.Array.ConvertAll(boards,t=>t.position);
            gait.Foley.Planted+=Hear;
        }

        void OnDestroy()
        {
            if (gait && gait.Foley) gait.Foley.Planted-=Hear;
        }

        public void ResetHall()
        {
            Stage=Beat.Quiet;
            shoe=falling=knocks=0;
            age=tick=noise=clock=fade=next=0;
            spooked=shut=heard=false;
            foreach(var print in prints) print.SetActive(false);
            Prompt=null;
            Point=null;
            barrier.enabled=true;
            returnStop.enabled=false;
            Slide(0);
            ResetBoards();
            ResetSupper();
        }

        void Slide(float t)
        {
            for(int i=0;i<2;i++)
                leaves[i].position=scratched.position+Vector3.right*((i==0?-1:1)*t*1.86f);
            barrier.enabled=t<.85f;
        }

        void ResetBoards()
        {
            floorLight.enabled=true;
            falling=0;
            for(int i=0;i<boards.Length;i++) boards[i].SetPositionAndRotation(level[i],Quaternion.identity);
        }

        void Shadow(float amount)
        {
            shadow.SetFloat(Rise,amount);
            silhouette.SetPropertyBlock(shadow);
            silhouette.enabled=amount>0;
        }

        void ResetSupper()
        {
            Shadow(0);
            noise=0;
            spooked=heard=false;
            dish.SetPositionAndRotation(home,Quaternion.identity);
            trolley.enabled=true;
            trolley.transform.position=parked;
            serving.intensity=2.3f;
            overhead.intensity=2.7f;
            for(int i=0;i<chairs.Length;i++) chairs[i].position=rest[i];
            spoon.SetPositionAndRotation(spoonRest,spoonRotation);
            highBack.position=backRest;
            diningGate.localPosition=Vector3.zero;
            china.Stop();
        }

        public void Enter()
        {
            Stage=Beat.Trail;
            age=tick=0;
            passage.Say("Those are my shoes.");
        }

        void China(Vector3 pos,AudioClip clip,float volume,float pitch=1)
        {
            china.transform.position=pos;
            china.pitch=pitch;
            china.PlayOneShot(clip,volume);
        }

        void Hear(TheoFoley.Contact foot)
        {
            if (Stage<Beat.Supper || Stage>Beat.Set || fade>0 || hands.Busy) return;
            float z=gait.transform.position.z;
            if (z<TableZ-3.2f || z>home.z+1.5f) return;
            if (foot.sneaking) return;
            noise=Mathf.Min(1.35f,noise+(foot.running?.54f:.11f));
            if (noise>.4f && !spooked)
            {
                spooked=true;
                China(gait.transform.position,clink,.52f,1.26f);
                passage.Thud(new Vector3(-2,0,z+.6f),.54f);
                passage.Say("Even the spoons can hear me.",2.4f);
            }
        }

        void Trail(Vector3 pos,float dt)
        {
            if (shoe>=prints.Length || prints[shoe].transform.position.z>pos.z+4.4f) return;
            tick-=dt;
            if (tick>0) return;
            var print=prints[shoe];
            print.SetActive(true);
            bool fast=print.transform.position.z>obstacle.transform.position.z;
            passage.ChildStep(print.transform.position,shoe,fast,.28f);
            tick=fast?.205f:.36f;
            shoe++;
        }

        bool Vault(BoxCollider bin,Vector3 pos,Keyboard keys,bool standing)
        {
            float offset=pos.z-bin.transform.position.z;
            if (!bin.enabled || Mathf.Abs(offset)>1.32f || hands.Busy) return false;
            Point=new Vector3(pos.x,.64f,bin.transform.position.z);
            Prompt=standing?"Space    Climb over":"Stand to climb";
            if (!standing || keys==null || !keys.spaceKey.wasPressedThisFrame) return false;
            hands.Vault(bin,-Mathf.Sign(offset));
            return true;
        }

        void BreakBoards()
        {
            // A projected window pattern should never hang over the hole.
            if (front>floorLight.bounds.min.z-.36f) floorLight.enabled=false;
            for(int i=0;i<boards.Length;i++)
            {
                float t=front-level[i].z;
                if (t<-.76f) break;
                if (i==falling && t>-.09f)
                {
                    falling++;
                    passage.Thud(level[i],.47f);
                }
                float fall=Mathf.Max(0,t);
                boards[i].SetPositionAndRotation(level[i]-Vector3.up*Mathf.Min(6,fall*fall*4),
                    Quaternion.Euler(0,0,(i%2==0?1:-1)*(Ease(t,-.76f,0)*2+Mathf.Min(75,fall*58))));
            }
        }

        public bool Tick(Vector3 pos,Keyboard keys,bool standing,float dt,System.Action<Vector3> warp,TheoMotor motor)
        {
            Prompt=null;
            Point=null;
            if (fade>0)
            {
                float before=fade;
                fade=Mathf.Max(0,fade-dt);
                if (before>.45f && fade<=.45f)
                {
                    motor.ResetPose();
                    age=0;
                    if (Stage==Beat.Breaking)
                    {
                        heard=false;
                        ResetBoards();
                        Stage=Beat.Knocking;
                        knocks=2;
                        Slide(0);
                        warp(new Vector3(0,.02f,scratched.position.z-1.2f));
                        passage.Say("Run when the doors part.");
                    }
                    else if (Stage==Beat.Flee)
                    {
                        StartEscape();
                        warp(new Vector3(0,.02f,TableZ+1));
                    }
                    else
                    {
                        Stage=Beat.Supper;
                        ResetSupper();
                        warp(new Vector3(0,.02f,EndZ+1.72f));
                        passage.Say("Stay low past the plates.");
                    }
                }
                return true;
            }
            age+=dt;
            if (Stage==Beat.Trail)
            {
                Trail(pos,dt);
                if (Vault(obstacle,pos,keys,standing)) return true;
                if (Mathf.Abs(pos.z-bench.position.z)<1.85f) Prompt="C    Crawl underneath";
                if (pos.z>scratched.position.z-1.68f)
                {
                    Stage=Beat.Knocking;
                    age=0;
                }
            }
            if (Stage==Beat.Knocking)
            {
                if (knocks<2 && age>=.46f+knocks*PaperSignal.KnockInterval)
                    passage.Knock(scratched.position+Vector3.up*.83f,knocks++);
                if (age>2 && !heard)
                {
                    heard=true;
                    passage.Roll(scratched.position);
                }
                Slide(Ease(age,2,3.27f));
                if (age>2.32f) Prompt="Shift    Run";
                if (age>3.2f && pos.z>scratched.position.z-.46f)
                {
                    Stage=Beat.Breaking;
                    passage.Thud(scratched.position,.75f);
                    age=0;
                    // The first joist is beyond the door. Start the collapse
                    // behind Theo, even if he was already pressing into the stop.
                    front=scratched.position.z-2.65f;
                }
            }
            if (Stage==Beat.Breaking)
            {
                // Let a sprint keep its lead without putting the collapsing
                // boards outside the camera. Slowing down is still dangerous.
                Prompt="Shift    Run";
                front=Mathf.Max(front+1.52f*dt,pos.z-1.72f);
                BreakBoards();
                if (pos.z>EndZ+.38f)
                {
                    Stage=Beat.Supper;
                    returnStop.enabled=true;
                    age=clock=0;
                    Prompt=null;
                    passage.Say("Two places. One plate.");
                }
                else if (front>pos.z+.12f) fade=.9f;
            }
            if (Stage>=Beat.Supper)
            {
                if (!shut)
                {
                    front+=dt*1.72f;
                    BreakBoards();
                    shut=front>EndZ+1;
                }
                return Supper(pos,keys,standing,dt);
            }
            return false;
        }

        bool Offer(Transform target,string line,Keyboard keys,bool standing,System.Action action)
        {
            Prompt=standing?"E    "+line:"Stand to reach";
            Point=target.position;
            if (!standing || keys==null || !keys.eKey.wasPressedThisFrame) return false;
            Vector3 retreat=target==spareChair ? new Vector3(.72f,0,-.5f) : Vector3.zero;
            hands.StartReach(target.position,action,stepBack:retreat,careful:true);
            return true;
        }

        void StartEscape()
        {
            Stage=Beat.Flee;
            age=next=0;
            front=TableZ-5;
            Shadow(1);
            passage.Say("Run.",1.65f);
        }

        bool Supper(Vector3 pos,Keyboard keys,bool standing,float dt)
        {
            bool Near(Transform t)=>Mathf.Abs(pos.z-t.position.z)<.93f && Mathf.Abs(pos.x-t.position.x)<1.36f;
            if (Stage<=Beat.Set)
            {
                noise=Mathf.Max(0,noise-dt*.36f);
                if (noise<.14f) spooked=false;
                if (noise>=1 && !hands.Busy) {fade=.9f;return true;}
                overhead.intensity=Mathf.Lerp(2.7f,.22f,noise);
                clock-=dt;
                if (clock<=0)
                {
                    clock=3.6f+Mathf.Sin(age);
                    passage.Thud(new Vector3(-3,0,TableZ+4+Mathf.Sin(age*.6f)*5),.28f);
                }
                if (Mathf.Abs(pos.z-table.position.z)<1.85f) Prompt="C    Stay below the table";
                if (Vault(trolley,pos,keys,standing)) return true;
                if (hands.Busy) return false;
                if (Stage==Beat.Supper)
                {
                    if (pos.z>home.z-1.1f) Prompt="A plate on the far side of the table";
                    if (Near(place)) Prompt="023    Missing a plate";
                    if (Near(dish)) return Offer(dish,"Take the spare plate",keys,standing,()=>{
                        Stage=Beat.Carrying;
                        age=0;
                        trolley.enabled=false;
                        passage.Roll(parked);
                        passage.Say("You kept my place.");
                    });
                }
                if (Stage==Beat.Carrying)
                {
                    trolley.transform.position=parked-Vector3.right*(2.08f*Ease(age,0,1.52f));
                    serving.intensity=Mathf.Lerp(2.3f,.38f,Ease(age,0,1.52f));
                    dish.SetPositionAndRotation(hand.position,Quaternion.identity);
                    if (Near(place)) return Offer(place,"Set the table for 023",keys,standing,()=>{
                        Stage=Beat.Set;
                        dish.SetPositionAndRotation(place.position,Quaternion.identity);
                        China(place.position,clink,.26f,1.4f);
                        passage.Say("Just like we used to.");
                    });
                    Prompt=Mathf.Abs(pos.z-TableZ)<1.3f ? "Move closer to 023" : "Bring the plate to 023";
                }
                if (Stage==Beat.Set && Near(spareChair))
                    return Offer(spareChair,"Pull out the chair",keys,standing,()=>{
                        Stage=Beat.Seated;
                        age=0;
                        China(spareChair.position,drag,.46f);
                    });
            }
            if (Stage==Beat.Seated)
            {
                float outwards=Ease(age,.58f,1.4f)-Ease(age,2.2f,3.15f);
                chairs[0].position=rest[0]+Vector3.right*.49f*outwards;
                if (age>2.2f && next==0)
                {
                    next=1;
                    China(rest[0],drag,.28f,.85f);
                }
                if (age>3.02f && age<5.32f)
                {
                    float move=Mathf.Sin((age-3.02f)*7);
                    spoon.position=spoonRest+new Vector3(.04f*move,.037f*Mathf.Abs(move),.068f*move);
                    spoon.rotation=Quaternion.AngleAxis(move*18,Vector3.up)*spoonRotation;
                    if (age>next)
                    {
                        next=age+.73f;
                        China(spoonRest,clink,.18f,1.64f);
                    }
                }
                if (age>5.32f)
                {
                    if (next>0)
                    {
                        China(place.position,drag,.81f,.68f);
                        next=-1;
                        passage.Thud(backRest,.86f);
                    }
                    for(int i=1;i<chairs.Length;i++)
                        chairs[i].position=rest[i]+Vector3.right*.48f*Ease(age,5.32f,5.75f);
                    Shadow(Ease(age,5.38f,6.63f));
                    overhead.intensity=2.7f*(1-Ease(age,5.67f,6.4f));
                    if (age>6.65f) StartEscape();
                }
            }
            if (Stage==Beat.Flee)
            {
                Prompt="Shift    Run";
                diningGate.localPosition=Vector3.up*4.2f*Ease(age,0,1.38f);
                front+=dt*1.87f;
                if (age>next)
                {
                    next=age+.48f;
                    passage.Thud(new Vector3(0,0,front),.63f);
                }
                if (pos.z>=exit.position.z) Stage=Beat.Safe;
                else if (front>pos.z-.45f) fade=.9f;
            }
            return false;
        }
    }
}
