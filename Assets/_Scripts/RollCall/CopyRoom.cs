using UnityEngine;

namespace Apeirophobia.RollCall
{
    // This room remembers contact events, not microphone or game audio.
    public sealed class CopyRoom : MonoBehaviour
    {
        public Transform leftDoor, rightDoor, shutter, finish;
        public GameObject stop, lightBeyond;
        public Renderer[] cutaway, sideOnly;
        public Light[] panes;
        public AudioSource mechanism;
        public AudioSource[] replies;
        public AudioClip slide, latch;
        public enum Passage { Closed, Collecting, Answering, Clear }
        public Passage Stage { get; private set; }
        public bool Finished { get; private set; }
        public string Prompt { get; private set; }

        // Keep a few actual shoe contacts in chronological order. A long pause
        // is shortened, but the timing of a walk-to-run or crouch is preserved.
        readonly TheoFoley.Contact[] trail = new TheoFoley.Contact[6];
        int count, index;
        float start, still, elapsed, due, pulse;
        bool side, ahead;
        Vector3 left, right, bottom;
        TheoGait gait;
        Renderer nearDoor;

        public void Initialize(TheoGait pose)
        {
            gait = pose;
            gait.Foley.Planted += Remember;
            left = leftDoor.position;
            right = rightDoor.position;
            bottom = shutter.position;
            nearDoor = rightDoor.GetComponent<Renderer>();
        }

        void OnDestroy()
        {
            if (gait && gait.Foley) gait.Foley.Planted -= Remember;
        }

        public void SetView(bool fromSide)
        {
            side = fromSide;
            nearDoor.forceRenderingOff = side && !stop.activeSelf;
            foreach (var part in cutaway) part.forceRenderingOff = side;
            foreach (var part in sideOnly) part.forceRenderingOff = !side;
        }

        public void ResetRoom()
        {
            Stage = Passage.Closed;
            Prompt = null;
            count = index = 0;
            elapsed = still = start = pulse = due = 0;
            Finished = ahead = false;
            stop.SetActive(true);
            lightBeyond.SetActive(false);
            leftDoor.position = left;
            rightDoor.position = right;
            shutter.position = bottom;
            mechanism.Stop();
            foreach (var voice in replies) voice.Stop();
            foreach (var pane in panes) pane.intensity = .72f;
        }

        void Remember(TheoFoley.Contact contact)
        {
            if (Stage != Passage.Collecting || gait.transform.position.z < left.z + .65f) return;
            if (count == trail.Length)
            {
                System.Array.Copy(trail,1,trail,0,trail.Length - 1);
                count--;
            }
            trail[count++] = contact;
        }

        void PlayCopy(TheoFoley.Contact print, Vector3 point, float gain)
        {
            var voice = replies[index % replies.Length];
            voice.transform.position = point;
            voice.pitch = print.pitch;
            voice.PlayOneShot(print.clip, print.level * gain);
        }

        void MoveMechanism(Vector3 point)
        {
            mechanism.transform.position = point;
            mechanism.PlayOneShot(slide,.37f);
        }

        public void Advance(Vector3 pos, TheoMotor motor, float dt)
        {
            if (Stage == Passage.Closed)
            {
                Stage = Passage.Collecting;
                MoveMechanism(left);
            }
            Prompt = null;
            start += dt;
            float opening = Mathf.SmoothStep(0,1,(start-.17f)/1.53f);
            leftDoor.position = left - Vector3.right * (opening * 1.82f);
            rightDoor.position = right + Vector3.right * (opening * 1.82f);
            if (opening > .95f && stop.activeSelf)
            {
                stop.SetActive(false);
                nearDoor.forceRenderingOff = side;
            }
            float z = pos.z;
            pulse = Mathf.Max(0,pulse - dt*4);
            foreach (var pane in panes)
                pane.intensity = Mathf.MoveTowards(pane.intensity,.72f,dt*(pulse > 0 ? 5 : 8));
            if (z < left.z) return;

            if (Stage == Passage.Collecting)
            {
                bool atGlass = z >= panes[1].transform.position.z - .42f;
                still = atGlass && motor.Velocity.sqrMagnitude < .012f ? still + dt : 0;
                if (z > bottom.z - 2.1f && still < .72f) Prompt = "Stand still.";
                if (still < .75f || count < 2) return;
                Stage = Passage.Answering;
                elapsed = 0;
                due = .27f;
                gait.HearSound(panes[0].transform.position,10f,.27f,scripted:true);
            }

            elapsed += dt;
            if (Stage == Passage.Answering)
            {
                // Stay by the glass long enough to hear the phrase. Leaving
                // the room suspends playback rather than opening it remotely.
                if (z < panes[0].transform.position.z - 1.5f)
                {
                    elapsed -= dt;
                    return;
                }
                if (index < count && elapsed >= due)
                {
                    int bay = Mathf.Min(panes.Length - 1,index * panes.Length / count);
                    var point = panes[bay].transform.position;
                    PlayCopy(trail[index], point, .79f);
                    pulse = 1;
                    panes[bay].intensity = 2.85f;
                    index++;
                    due = elapsed + (index < count
                        ? Mathf.Clamp(trail[index].time - trail[index-1].time,.15f,.85f)
                        : .89f);
                }
                if (index == count && elapsed >= due)
                {
                    Stage = Passage.Clear;
                    elapsed = 0;
                    MoveMechanism(bottom);
                    mechanism.PlayOneShot(latch,.39f);
                    lightBeyond.SetActive(true);
                }
            }
            if (Stage != Passage.Clear) return;

            shutter.position = bottom + Vector3.up * (3.65f * Mathf.SmoothStep(0,1,(elapsed-.16f)/1.68f));
            if (!ahead && z > bottom.z + .86f)
            {
                // One of his own steps arrives before he reaches the last desk.
                ahead = true;
                PlayCopy(trail[count-1], finish.position + Vector3.left,.74f);
                gait.HearSound(finish.position, 6f,.42f,scripted:true);
            }
            Finished = z >= finish.position.z;
        }
    }
}
