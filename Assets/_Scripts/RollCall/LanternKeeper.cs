using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Apeirophobia.RollCall
{
    public sealed class LanternKeeper : MonoBehaviour
    {
        public Animator actor;
        public Transform flame;
        public Light glow;
        public KeeperFoley foley;
        public Transform head;
        public AnimationClip[] motions;
        public SkinnedMeshRenderer coat;

        public enum Motion { Listen, Rounds, Pursue, Inspect, Seize, Hush, Attendance, Shelve, Spent, Brace, Pivot }
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] clips;
        public Motion Current { get; private set; }
        float turnRate, look, shuffle, plant;
        Vector3 momentum;
        float speed, stride, clock, fade;
        Vector3 anchor;
        float aisleX, floorY, aisleEnd;
        MaterialPropertyBlock reveal;
        static readonly int Window = Shader.PropertyToID("_Window");

        public Vector3 Position => transform.position;
        public Vector3 Forward => transform.forward;
        public bool InGallery { get; private set; }
        NightShift shift;
        public bool Later => shift && shift.Active;

        public Vector3 Route(bool outward) => Later ?
            anchor+Vector3.forward*(outward ? 2.34f : -1.45f) : InGallery ?
            anchor + Vector3.forward*(outward ? 2.03f : -.84f) : anchor + (outward ?
            new Vector3(Lane,0,.88f) : new Vector3(-Lane,0,-.22f));

        public Vector3 Reachable(Vector3 point)
        {
            if (Later)
                return new Vector3(Mathf.Clamp(point.x,-.15f,.14f),0,
                    Mathf.Clamp(point.z,anchor.z-2.64f,anchor.z+2.49f));
            if (InGallery)
                return new Vector3(Mathf.Clamp(point.x,aisleX-.12f,aisleX+.14f),floorY,
                    Mathf.Clamp(point.z,anchor.z-3.6f,anchor.z+aisleEnd));
            // Keep the Keeper on the circuit around the two bookcases. Project
            // every sound, sighting and step onto its nearest accessible edge.
            var p = point-anchor;
            float x = Mathf.Clamp(p.x,-Lane,Lane);
            float z = Mathf.Clamp(p.z,-End,End);
            if (Lane-Mathf.Abs(x) < End-Mathf.Abs(z)) x = Mathf.Sign(x)*Lane;
            else z = Mathf.Sign(z)*End;
            return anchor + new Vector3(x,0,z);
        }

        // The island extends 0.4 m across and 1.64 m along either side of
        // the pendant. Leave room for the coat and the swinging lantern.
        const float Lane = 1.36f, End = 2.42f;
        public Vector3 SortingStop => anchor + new Vector3(-Lane,0,1.12f);

        Vector3 NextCorner(Vector3 goal)
        {
            var a = Position-anchor;
            var b = Reachable(goal)-anchor;
            bool side = Mathf.Abs(a.x)>=Lane-.01f;
            bool end = Mathf.Abs(a.z)>=End-.01f;
            bool toSide = Mathf.Abs(b.x)>=Lane-.001f;
            bool toEnd = Mathf.Abs(b.z)>=End-.001f;
            if ((side && toSide && a.x*b.x>0) || (end && toEnd && a.z*b.z>0))
                return anchor+b;

            // On opposite edges take the shorter way round. At a corner
            // prefer the next edge so a turn never targets the current foot.
            if (side && toSide)
            {
                float z = Mathf.Sign(a.z+b.z)*End;
                return anchor+new Vector3(end && a.z*z>0 ? b.x : a.x,0,z);
            }
            if (end && toEnd)
            {
                float x = Mathf.Sign(a.x+b.x)*Lane;
                return anchor+new Vector3(x,0,side && a.x*x>0 ? b.z : a.z);
            }
            return anchor+(side ? new Vector3(a.x,0,b.z) : new Vector3(b.x,0,a.z));
        }

        public void ResetRoute(Vector3 origin,bool gallery=false,NightShift patrol=null,float laneCentre=0,bool raised=false,float farLimit=2.14f)
        {
            shift = patrol;
            aisleX = laneCentre;
            floorY = raised ? origin.y : 0;
            aisleEnd = farLimit;
            InGallery = gallery || Later;
            anchor = origin;
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(Route(InGallery),InGallery ? Quaternion.Euler(0,180,0) : Quaternion.identity);
            speed = stride = clock = fade = 0;
            momentum = Vector3.zero;
            look = shuffle = plant = turnRate = 0;
            Current = Motion.Listen;
            foley.ResetSounds();
            coat.SetPropertyBlock(null);
            if (!graph.IsValid()) return;
            for (int i=0;i<clips.Length;i++)
            {
                clips[i].SetTime(0);
                mixer.SetInputWeight(i,i==0 ? 1 : 0);
            }
            if (isActiveAndEnabled) graph.Evaluate(0);
        }

        void OnEnable()
        {
            graph = PlayableGraph.Create("Night rounds");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph,"Keeper",actor);
            clips = new AnimationClipPlayable[motions.Length];
            mixer = AnimationMixerPlayable.Create(graph,clips.Length);
            for (int i=0;i<clips.Length;i++)
            {
                clips[i] = AnimationClipPlayable.Create(graph,motions[i]);
                graph.Connect(clips[i],0,mixer,i);
                mixer.SetInputWeight(i,i==0 ? 1 : 0);
            }
            output.SetSourcePlayable(mixer);
            graph.Play();
            graph.Evaluate(0);
        }

        void OnDisable()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        public void Move(Vector3 goal,Vector3 face,float pace,float dt,Motion pose)
        {
            if (!InGallery && pace>0) goal = NextCorner(goal);

            var delta = goal-Position;
            float distance = delta.magnitude;
            bool burst = pace>1.6f;
            Vector3 heading = distance>(InGallery ? .15f : .01f) && pace>0 ? delta : face-Position;
            float yaw = Vector3.SignedAngle(Forward,heading,Vector3.up);
            float maxTurn = burst ? 224 : pose==Motion.Hush ? 52 : 118;
            turnRate = Mathf.MoveTowards(turnRate,Mathf.Clamp(yaw*4.7f,-maxTurn,maxTurn),dt*(burst ? 780 : 395));
            float turn = Mathf.Sign(turnRate)*Mathf.Min(Mathf.Abs(turnRate*dt),Mathf.Abs(yaw));
            transform.Rotate(0,turn,0);
            look = Mathf.Lerp(look,Mathf.Clamp(yaw*.65f,-48,48),1-Mathf.Exp(-dt*15));

            float align = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.91f,Vector3.Dot(Forward,delta.normalized)));
            float brake = burst || speed>1.2f ? 8.4f : 2.85f;
            float target = Mathf.Min(pace*align,Mathf.Sqrt(2*brake*distance));
            speed = Mathf.MoveTowards(speed,target,dt*(target<speed ? brake : burst ? 8.6f : 1.62f));
            if (pace>0 && align>.1f) momentum = delta.normalized;
            // Take a short settling step when interrupted. Never drift during a grab.
            float travel = speed*dt;
            if (pace>0) travel = Mathf.Min(travel,distance);
            if (pose==Motion.Seize || pose==Motion.Brace || pose==Motion.Spent) speed = travel = 0;
            Vector3 point = Reachable(Position+momentum*travel);
            float step = Vector3.Distance(point,Position);
            transform.position = point;
            Motion next = pose;
            if (step>.09f*dt) next = burst ? Motion.Pursue : Motion.Rounds;
            else if (Mathf.Abs(turnRate)>55 && (pose==Motion.Listen || pose==Motion.Inspect))
                next = Motion.Pivot;

            if (next!=Current)
            {
                Current = next;
                if (next!=Motion.Rounds && next!=Motion.Pursue) clips[(int)next].SetTime(0);
                if (next==Motion.Pivot || next==Motion.Shelve || next==Motion.Attendance) foley.Cloth(.29f);
            }
            stride += step/(burst ? 1.92f : 1.18f);
            if (stride>=.5f)
            {
                stride -= .5f;
                plant = 1-plant;
                foley.Step(burst,false);
            }
            if (next==Motion.Pivot)
            {
                shuffle += Mathf.Abs(turn);
                if (shuffle>=62)
                {
                    shuffle -= 62;
                    foley.Step(false,true);
                }
            }
            float blend = 1-Mathf.Exp(-dt*(burst || next==Motion.Seize ? 15 : 8));
            for (int i=0;i<clips.Length;i++)
            {
                bool gait = i==(int)Motion.Rounds || i==(int)Motion.Pursue;
                if (gait) clips[i].SetTime((stride+.5f*plant)*motions[i].length);
                else clips[i].SetTime(clips[i].GetTime()+dt);
                mixer.SetInputWeight(i,Mathf.Lerp(mixer.GetInputWeight(i),i==(int)next ? 1 : 0,blend));
            }
            graph.Evaluate(0);
            // Add a short gaze lead to the freshly sampled neck pose.
            head.rotation = Quaternion.AngleAxis(look,Vector3.up)*head.rotation;
            clock += dt;
            glow.intensity = 2.15f+.08f*Mathf.Sin(clock*9)+.045f*Mathf.Sin(clock*17);
        }

        // Only cut away pixels between the camera and Theo. His hiding place
        // stays legible even when the Keeper walks across the foreground.
        public void Reveal(Vector3 pos,float dt)
        {
            if (!isActiveAndEnabled) return;
            fade = Mathf.MoveTowards(fade,Mathf.Abs(pos.z-Position.z)<3.2f ? 1 : 0,dt*6);
            reveal ??= new MaterialPropertyBlock();
            reveal.SetVector(Window,new Vector4(pos.x,pos.y+.49f,pos.z,fade));
            coat.SetPropertyBlock(reveal);
        }
    }
}
