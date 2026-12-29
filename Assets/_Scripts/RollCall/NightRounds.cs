using UnityEngine;

namespace Apeirophobia.RollCall
{
    public sealed class NightRounds : MonoBehaviour
    {
        public Transform patrol;
        public Light search;
        public Renderer beam;
        public AudioSource wind;
        public AudioClip alarm;
        public string Prompt { get; private set; }
        public float Darkness => Mathf.Clamp01(recovery * 2.4f);

        static readonly int Tint = Shader.PropertyToID("_Tint");
        MaterialPropertyBlock haze;
        System.Action<Vector3> place;
        float phase, exposure, recovery, warning;

        public void ResetRounds(System.Action<Vector3> move)
        {
            haze ??= new MaterialPropertyBlock();
            place = move;
            phase = exposure = recovery = warning = 0;
            Prompt = null;
            wind.Stop();
            patrol.gameObject.SetActive(false);
        }

        public bool Tick(TheoMotor motor, TheoContact hands, bool onWatch, float dt)
        {
            Prompt = null;
            if (patrol.gameObject.activeSelf != onWatch) patrol.gameObject.SetActive(onWatch);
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
            return false;
        }
    }
}
