using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The red thread is wound around three footboards. The patrol never
    // rewinds a solved pull, even when it drives Theo out of the aisle.
    public sealed class NightRounds : MonoBehaviour
    {
        public Transform[] reels, loops;
        public Light[] lights;
        public Transform patrol;
        public Light search;
        public Renderer beam;
        public AudioSource wind;
        public AudioClip click, jam, alarm;
        public string Prompt { get; private set; }
        public float Darkness => Mathf.Clamp01(recovery * 2.4f);
        public int Linked { get; private set; }

        static readonly int[] Order = { 2, 0, 1 };
        static readonly int Tint = Shader.PropertyToID("_Tint");
        MaterialPropertyBlock haze;
        System.Action<Vector3> place;
        readonly float[] tensions = new float[3];
        int selected;
        float phase, exposure, recovery, reminder, warning;
        bool failed;
        PaperSignal signal;

        public void ResetRounds(PaperSignal paper, System.Action<Vector3> move)
        {
            signal = paper;
            haze ??= new MaterialPropertyBlock();
            place = move;
            Linked = 0;
            phase = exposure = reminder = recovery = warning = 0;
            Prompt = null;
            failed = false;
            wind.Stop();
            patrol.gameObject.SetActive(false);
            for (int i = 0; i < reels.Length; i++)
            {
                tensions[i] = 0;
                SetReel(i,0);
                lights[i].enabled = false;
            }
        }

        void SetReel(int i,float t)
        {
            reels[i].rotation = Quaternion.Euler(0,180,0) * Quaternion.AngleAxis(t * 268,Vector3.right);
            loops[i].position = reels[i].position + new Vector3(.115f,-.24f-.098f*t,0);
            lights[i].color = Color.Lerp(new Color(1,.15f,.06f),new Color(1,.71f,.26f),t);
            lights[i].intensity = .27f + .52f*t;
        }

        void Tug()
        {
            if (signal.Stage != PaperSignal.Chapter.Thread) return;
            wind.transform.position = reels[selected].position;
            bool correct = selected == Order[Linked];
            // A new first tug can immediately start a fresh sequence.
            Linked = correct ? Linked + 1 : selected == Order[0] ? 1 : 0;
            wind.pitch = correct ? .87f + .11f*Linked : .83f;
            wind.PlayOneShot(correct ? click : jam,correct ? .64f : .36f);
            failed = !correct;
            reminder = 2.4f;
            if (Linked == Order.Length) signal.FreeThread();
        }

        public bool Tick(TheoMotor motor, TheoContact hands, Keyboard keys, float dt)
        {
            Prompt = null;
            var chapter = signal.Stage;
            bool puzzle = chapter == PaperSignal.Chapter.Thread;
            bool onWatch = puzzle || signal.Carrying;
            if (patrol.gameObject.activeSelf != onWatch) patrol.gameObject.SetActive(onWatch);
            for (int i = 0; i < reels.Length; i++)
            {
                bool wound = System.Array.IndexOf(Order,i) < Linked;
                float t = Mathf.MoveTowards(tensions[i],wound ? 1 : 0,dt*2.6f);
                if (t != tensions[i]) SetReel(i,t);
                tensions[i] = t;
                lights[i].enabled = puzzle;
            }
            if (!onWatch)
            {
                exposure = recovery = 0;
                return false;
            }
            if (recovery > 0)
            {
                recovery = Mathf.Max(0,recovery-dt);
                return true;
            }
            Vector3 pos = motor.transform.position;
            phase += dt;
            reminder -= dt;
            warning -= dt;
            // Sweep across the aisle as well as along it. The footboards are
            // sheltered, and a sprint widens the patrol's hearing radius.
            float z = 10.15f + 1.95f*Mathf.Sin(phase*.81f);
            var pool = new Vector3(.51f+.54f*Mathf.Sin(phase*1.44f),0,z);
            patrol.position = new Vector3(.2f,3.67f,z);
            patrol.rotation = Quaternion.FromToRotation(Vector3.down,pool-patrol.position);
            float range = Vector3.ProjectOnPlane(pos-pool,Vector3.up).magnitude;
            bool seen = pos.x > -.72f && motor.CrouchAmount < .52f && !hands.Busy &&
                        range < 1.21f + motor.RunAmount*.94f;
            exposure = Mathf.MoveTowards(exposure,seen ? 1 : 0,dt*(seen ? 1.72f : 2.7f));
            search.color = Color.Lerp(new Color(1,.77f,.48f),new Color(1,.1f,.03f),exposure);
            search.intensity = 17 + 16*exposure;
            haze.SetColor(Tint,search.color);
            beam.SetPropertyBlock(haze);
            if (exposure >= 1)
            {
                wind.transform.position = pos;
                wind.pitch = .85f;
                wind.PlayOneShot(alarm,.38f);
                motor.ResetPose();
                place(new Vector3(-.46f,.02f,pos.z < 10.15f ? 7.09f : 13.54f));
                exposure = 0;
                recovery = .68f;
                warning = 4.6f;
                return true;
            }
            if (hands.Busy) return false;
            if (pos.z > 6.8f && (range < 2.8f || warning > 0))
                Prompt = "C    Stay low     •     The beds cast a shadow";
            if (!puzzle) return false;
            if (reminder > 0 && failed) Prompt = "The thread slipped.     N    Check the order";
            else if (Prompt == null) Prompt = $"Red thread    {Linked} / 3      N    Note";
            for (int i = 0; i < loops.Length; i++)
            {
                Vector3 d = pos - loops[i].position;
                if (Mathf.Abs(d.z) > .83f || d.x < -.12f || d.x > 1.54f) continue;
                if (exposure > .08f)
                {
                    Prompt = "C    Duck or move closer to the bed";
                    return false;
                }
                if (motor.CrouchAmount > .01f)
                {
                    Prompt = "Stand by the red loop";
                    return false;
                }
                Prompt = reminder > 0 && failed ? "The thread slipped.     N    Check the order" : $"E    Pull loop     {Linked} / 3      N    Note";
                if (keys == null || !keys.eKey.wasPressedThisFrame) return false;
                selected = i;
                hands.StartReach(loops[i].position,Tug);
                return true;
            }
            return false;
        }
    }
}
