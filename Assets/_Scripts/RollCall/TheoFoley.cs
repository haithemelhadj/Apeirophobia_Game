using UnityEngine;

namespace Apeirophobia.RollCall
{
    // Both controllers share this small bank. Only the movement that owns the
    // feet advances it, never a world-space delta across a doorway.
    public sealed class TheoFoley : MonoBehaviour
    {
        public AudioClip[] walk, run, sneak, coat;
        public AudioClip latch, drawer;
        public AudioSource left, right, fabric, handling;
        [Range(0,1)] public float gain = .66f;

        public readonly struct Contact
        {
            public readonly AudioClip clip;
            public readonly float time, pitch, level;
            public Contact(AudioClip clip, float pitch, float level)
            {
                this.clip = clip;
                this.pitch = pitch;
                this.level = level;
                time = Time.time;
            }
        }

        public event System.Action<Contact> Planted;
        readonly System.Random random = new System.Random(21);
        bool low, second;
        AudioClip previous;
        float last, travel, legacyPhase;
        public static TheoFoley Attach(Transform player)
        {
            var instance = Instantiate(Resources.Load<GameObject>("TheoFoley"),player,false).GetComponent<TheoFoley>();
            instance.ResetSteps();
            return instance;
        }

        public void ResetSteps()
        {
            left.Stop();
            right.Stop();
            fabric.Stop();
            handling.Stop();
            previous = null;
            low = second = false;
            last = -1;
            travel = legacyPhase = 0;
        }

        public void Cloth(float volume) => fabric.PlayOneShot(coat[random.Next(coat.Length)],volume * gain);
        public void Click() => handling.PlayOneShot(latch,.34f * gain);
        public void Slide() => handling.PlayOneShot(drawer,.24f * gain);

        void Posture(bool down)
        {
            if (low == down) return;
            low = down;
            fabric.PlayOneShot(coat[down ? 0 : 1], gain * .38f);
        }

        public void Animate(float phase, float advance, float distance, float running, float crouch)
        {
            Posture(crouch > .52f);
            if (distance < .0001f) return;
            travel += distance;
            // Theo's retargeted clips plant at .04 and .54 of a full gait cycle.
            float sincePlant = Mathf.Repeat(phase - .04f, .5f);
            if (sincePlant + advance >= .5f && travel >= .076f)
                Plant(running > .46f, Mathf.Abs(transform.position.x) < .85f);
        }

        // The original Rigidbody character uses different strides and a grounded
        // state. Ignore teleports, ladders and movement into a wall.
        public void Legacy(float distance, float pace, bool fast, bool crouch, bool grounded)
        {
            if (Time.deltaTime <= 0) return;
            Posture(crouch);
            if (!grounded || distance > 1.25f)
            {
                legacyPhase = 0;
                return;
            }
            if (distance < .0002f) return;
            // Count distance so multiple render frames per physics tick do not
            // slow the cadence of a non-interpolated Rigidbody.
            float stepsPerSecond = crouch ? 1.95f : fast ? 3.9f : 2.68f;
            legacyPhase += distance * stepsPerSecond / Mathf.Max(.1f, pace);
            if (legacyPhase < 1) return;
            legacyPhase %= 1;
            Plant(fast,false);
        }

        void Plant(bool fast, bool carpet)
        {
            if (Time.time - last < .15f) return;
            last = Time.time;
            travel = 0;
            var bank = low ? sneak : fast ? run : walk;
            int index = random.Next(bank.Length);
            if (previous == bank[index]) index = (index + 1) % bank.Length;
            previous = bank[index];
            float volume = gain * (low ? .38f : fast ? .84f : .56f);
            volume *= (carpet ? .76f : 1) * (.92f + .08f * (float)random.NextDouble());
            var voice = second ? right : left;
            second = !second;
            voice.pitch = .965f + .07f * (float)random.NextDouble();
            voice.PlayOneShot(previous,volume);
            Planted?.Invoke(new Contact(previous, voice.pitch, volume));
        }
    }
}
