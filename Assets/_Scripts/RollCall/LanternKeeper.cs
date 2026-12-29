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
        public AudioSource boots;
        public AudioClip[] heels;
        public AnimationClip[] motions;
        public SkinnedMeshRenderer coat;

        enum Motion { Listen, Rounds, Pursue, Inspect, Seize }
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] clips;
        Motion current;
        float speed, stride, clock, fade;
        int foot;
        Vector3 anchor;
        MaterialPropertyBlock reveal;
        static readonly int Window = Shader.PropertyToID("_Window");

        public Vector3 Position => transform.position;
        public Vector3 Forward => transform.forward;
        public Vector3 Route(bool outward) => anchor + (outward ?
            new Vector3(-.48f,0,2.64f) : new Vector3(.51f,0,-.98f));

        public Vector3 Reachable(Vector3 point)
        {
            float z = Mathf.Clamp(point.z-anchor.z,-1.01f,2.74f);
            float widen = Mathf.InverseLerp(1.58f,2.48f,z);
            float start = Mathf.InverseLerp(-.25f,-1,z);
            float x = Mathf.Clamp(point.x-anchor.x,.68f-1.37f*widen-.97f*start,
                1.02f+.55f*widen+.21f*start);
            return anchor + new Vector3(x,0,z);
        }

        public void ResetRoute(Vector3 origin)
        {
            anchor = origin;
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(Route(false),Quaternion.identity);
            speed = stride = clock = fade = 0;
            foot = 0;
            current = Motion.Listen;
            if (boots.isPlaying) boots.Stop();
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

        public void Move(Vector3 goal,Vector3 face,float pace,float dt,bool inspect,bool grab)
        {
            // Take the inside corner at the end of the desk in either direction.
            var bend = anchor+new Vector3(.74f,0,1.65f);
            if ((Position.z < bend.z-.08f && goal.z>bend.z+.08f) ||
                (Position.z > bend.z+.08f && goal.z<bend.z-.08f))
                goal = bend;
            var delta = goal - Position;
            float distance = delta.magnitude;
            Vector3 heading = distance>.18f && pace>0 ? delta : face-Position;
            if (heading.sqrMagnitude>.002f)
            {
                var rotation = Quaternion.LookRotation(heading);
                transform.rotation = Quaternion.RotateTowards(transform.rotation,rotation,
                    (pace>1.5f ? 290f : 144f)*dt);
            }
            float align = Mathf.Clamp01(Vector3.Dot(Forward,delta.normalized)*1.65f);
            speed = Mathf.MoveTowards(speed,pace*align,dt*5);
            float step = grab || pace==0 ? 0 : Mathf.Min(speed*dt,distance);
            if (step>0)
            {
                Vector3 nextPoint = Reachable(Position+delta.normalized*step);
                step = Vector3.Distance(Position,nextPoint);
                transform.position = nextPoint;
            }
            Motion next = grab ? Motion.Seize : step>.03f*dt ?
                (pace>1.5f ? Motion.Pursue : Motion.Rounds) :
                inspect ? Motion.Inspect : Motion.Listen;
            if (next!=current)
            {
                current = next;
                if (grab) clips[(int)Motion.Seize].SetTime(0);
            }
            stride += step/(next==Motion.Pursue ? 1.96f : 1.27f);
            if (stride >= .5f)
            {
                stride -= .5f;
                boots.pitch = .72f+.036f*(foot%4);
                boots.PlayOneShot(heels[foot++%heels.Length],pace>1.5f ? .76f : .48f);
            }
            for (int i=0;i<clips.Length;i++)
            {
                bool gait = i==(int)Motion.Rounds || i==(int)Motion.Pursue;
                if (gait) clips[i].SetTime((stride+.5f*(foot%2))*motions[i].length);
                else clips[i].SetTime(clips[i].GetTime()+dt);
                mixer.SetInputWeight(i,Mathf.Lerp(mixer.GetInputWeight(i),
                    i==(int)next ? 1 : 0,1-Mathf.Exp(-dt*11)));
            }
            graph.Evaluate(0);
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
