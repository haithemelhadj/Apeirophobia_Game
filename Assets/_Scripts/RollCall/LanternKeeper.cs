using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Apeirophobia.RollCall
{
    // The reading aisle has fixed furniture. Stay in the walkable strip between
    // the desk and short stack, widening at the far end beyond both pieces.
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
            new Vector3(-.48f,0,2.64f) : new Vector3(.51f,0,-.98f));

        public Vector3 Reachable(Vector3 point)
        {
            if (Later)
                return new Vector3(Mathf.Clamp(point.x,-.15f,.14f),0,
                    Mathf.Clamp(point.z,anchor.z-2.64f,anchor.z+2.49f));
            if (InGallery)
                return new Vector3(Mathf.Clamp(point.x,aisleX-.12f,aisleX+.14f),floorY,
                    Mathf.Clamp(point.z,anchor.z-3.6f,anchor.z+aisleEnd));
            float z = Mathf.Clamp(point.z-anchor.z,-1.01f,2.74f);
            float widen = Mathf.InverseLerp(1.58f,2.48f,z);
            float start = Mathf.InverseLerp(-.25f,-1,z);
            float x = Mathf.Clamp(point.x-anchor.x,.68f-1.37f*widen-.97f*start,
                1.02f+.55f*widen+.21f*start);
            return anchor + new Vector3(x,0,z);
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
            var bend = anchor+new Vector3(.74f,0,1.65f);
            if (!InGallery && ((Position.z < bend.z-.08f && goal.z>bend.z+.08f) ||
                (Position.z > bend.z+.08f && goal.z<bend.z-.08f)))
                goal = bend;

            var delta = goal-Position;
            float distance = delta.magnitude;
            bool burst = pace>1.6f;
            Vector3 heading = distance>.15f && pace>0 ? delta : face-Position;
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
