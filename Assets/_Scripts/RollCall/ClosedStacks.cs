using UnityEngine;

namespace Apeirophobia.RollCall
{
    // The arch repeats one bay earlier. Only Theo crosses the seam.
    public sealed class ClosedStacks : MonoBehaviour
    {
        public Transform leftDoor, rightDoor, arch, repeat, exit, gate, carriage;
        public GameObject doorStop, invertedRoom, finalLight;
        public Renderer[] cutaway, sideOnly;
        public Light[] pools;
        public Renderer[] bulbs;
        public AudioSource rollers, footfalls;
        public AudioClip[] heels;
        public AudioClip grinding;

        public enum Passage { Shut, Aisle, Returned, Released }
        public Passage Stage { get; private set; }
        public float Shade { get; private set; }
        public float Listen { get; private set; }
        public string Prompt { get; private set; }
        public string Thought { get; private set; }
        public bool Complete { get; private set; }

        TheoGait gait;
        ReadingRoom room;
        KeeperRules rules;
        Vector3 leftHome, rightHome, gateHome, carriageHome;
        Quaternion across;
        Renderer nearDoor;
        bool sideView;
        float[] brightness;
        float doorAge, foldAge, releaseAge, distance, rest, lookTime, echoDelay, lampPulse;
        int shoe, extinguished;
        bool lastSound;
        // Gaps in the second cadence leave room to doubt whose shoes those were.
        static readonly float[] DelayPattern = { .244f, .19f, .26f, .16f, .212f, .285f, .18f };
        bool extraStep, following, moved, shifted;

        public void Initialize(TheoGait pose, ReadingRoom reading,KeeperRules gallery)
        {
            gait = pose;
            room = reading;
            rules = gallery;
            rules.Initialize();
            leftHome = leftDoor.position;
            rightHome = rightDoor.position;
            gateHome = gate.position;
            across = gate.rotation;
            nearDoor = rightDoor.GetComponent<Renderer>();
            carriageHome = carriage.position;
            brightness = new float[pools.Length];
            for (int i=0; i<pools.Length; i++) brightness[i] = pools[i].intensity;
        }

        public void ResetPassage()
        {
            Stage = Passage.Shut;
            doorAge = foldAge = releaseAge = distance = rest = lookTime = echoDelay = lampPulse = 0;
            Shade = Listen = 0;
            Complete = extraStep = moved = following = shifted = false;
            Prompt = Thought = null;
            leftDoor.position = leftHome;
            rightDoor.position = rightHome;
            SetGate(1);
            carriage.position = carriageHome;
            doorStop.SetActive(true);
            invertedRoom.SetActive(false);
            finalLight.SetActive(false);
            lastSound = false;
            shoe = extinguished = 0;
            footfalls.Stop();
            rollers.Stop();
            for (int i=0; i<pools.Length; i++)
            {
                pools[i].intensity = brightness[i];
                bulbs[i].enabled = true;
            }
        }

        public void SetView(bool side)
        {
            sideView = side;
            nearDoor.forceRenderingOff = side && !doorStop.activeSelf;
            foreach (var panel in cutaway) panel.forceRenderingOff = side;
            foreach (var beam in sideOnly) beam.forceRenderingOff = !side;
        }

        static float Fade(float t,float start,float end) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        // Pull clear of the player before turning the case flush with the wall.
        // A translation alone leaves it looking like a barrier in side view.
        void SetGate(float t)
        {
            float slide = Fade(t,0,.66f);
            float turn = Fade(t,.66f,1);
            gate.SetPositionAndRotation(gateHome - Vector3.right * (3.23f * slide),
                across * Quaternion.Euler(0,-90 * turn,0));
        }

        void Grind(Vector3 source, float volume)
        {
            rollers.transform.position = source;
            rollers.PlayOneShot(grinding, volume);
        }

        void Step(Vector3 where, float level)
        {
            var source = footfalls;
            source.transform.position = where + Vector3.up * .09f;
            int index = shoe++ % heels.Length;
            source.pitch = .79f + .018f * index;
            source.PlayOneShot(heels[index], level);
        }

        // Count travelled metres so a run changes both cadences. A single heavy
        // step outlasts the child's shoes, even when he stops against a shelf.
        void Trail(Vector3 pos, TheoMotor motor, float dt, bool look)
        {
            bool walking = motor.Velocity.sqrMagnitude > .018f;
            bool inLoop = Stage == Passage.Returned && pos.z > arch.position.z + .7f;
            if (walking)
            {
                rest = 0;
                moved = true;
                distance += motor.Velocity.magnitude * dt;
                float stride = Mathf.Lerp(.43f, .63f, motor.RunAmount);
                if (distance >= stride)
                {
                    distance %= stride;
                    // Preserve the stranger's old variation sequence without doubling Theo.
                    shoe++;
                    if (Stage != Passage.Released && pos.z > leftHome.z + 3.2f && !look)
                    {
                        following = inLoop || shoe % 9 < 6;
                        extraStep = false;
                        echoDelay = DelayPattern[shoe % DelayPattern.Length] * (1 - motor.RunAmount * .35f);
                    }
                }
            }
            else rest += dt;

            float gap = inLoop ? 1.56f : 3.35f;
            var behind = pos - Vector3.forward * gap + Vector3.left * .43f;
            if (look) following = false;
            if (following && (echoDelay -= dt) <= 0)
            {
                following = false;
                Step(behind, inLoop ? .34f : .19f);
            }
            if (Stage == Passage.Released) return;

            if (!walking && moved && rest > .67f && pos.z > leftHome.z + 3.2f)
            {
                moved = false;
                extraStep = true;
                lampPulse = 1;
                Step(behind, inLoop ? .67f : .46f);
                gait.HearSound(behind, 6f, .62f, scripted: true);
            }
            if (!inLoop) return;

            if (rules.Active && !rules.Released)
            {
                lookTime = 0;
                return;
            }
            if (look) lookTime = 1.25f;
            bool listening = extraStep && !walking;
            if (listening && lookTime > 0)
            {
                Stage = Passage.Released;
                following = false;
                releaseAge = 0;
                Grind(gate.position, .77f);
                gait.Hesitate();
                return;
            }
            if (listening && rest > 2.1f) Prompt = "Q    Look back";
            else if (pos.z > gate.position.z - 2.7f || foldAge > 10)
                Prompt = "Stand still. Listen.";
        }

        public void Enter()
        {
            if (Stage != Passage.Shut) return;
            Stage = Passage.Aisle;
            Grind(leftHome, .46f);
        }

        // Return the distance to subtract from Theo's position after movement.
        public float Advance(Vector3 pos, TheoMotor motor, bool look, float dt)
        {
            Prompt = Thought = null;
            if (Stage == Passage.Shut) return 0;
            doorAge += dt;
            float slide = Fade(doorAge,.1f,1.81f);
            leftDoor.position = leftHome - Vector3.right * (slide * 1.82f);
            rightDoor.position = rightHome + Vector3.right * (slide * 1.82f);
            if (slide > .95f && doorStop.activeSelf)
            {
                doorStop.SetActive(false);
                nearDoor.forceRenderingOff = sideView;
            }
            room.SetDoorOpening(slide);
            if (pos.z < leftHome.z)
            {
                Listen = Shade = 0;
                return 0;
            }

            if (!shifted && pos.z > carriageHome.z + 1.72f)
            {
                shifted = true;
                Grind(carriageHome, .64f);
            }
            if (shifted)
                carriage.position = Vector3.MoveTowards(carriage.position, carriageHome + Vector3.right * 1.04f, .66f * dt);

            if (Stage == Passage.Aisle && pos.z >= repeat.position.z)
            {
                Stage = Passage.Returned;
                SetGate(0);
                invertedRoom.SetActive(true);
                rules.ResetBay(true);
                extinguished = pools.Length / 2;
                following = extraStep = moved = false;
                footfalls.Stop();
                distance = lookTime = rest = 0;
                Shade = 1;
                Grind(gateHome, .42f);
                return repeat.position.z - arch.position.z;
            }

            lookTime = Mathf.Max(0, lookTime - dt);
            lampPulse = Mathf.Max(0, lampPulse - dt * 2.44f);
            if (Stage == Passage.Aisle)
                Shade = .58f * Fade(pos.z,repeat.position.z-.93f,repeat.position.z);
            else
            {
                foldAge += dt;
                Shade = 1 - Fade(foldAge,.05f,.47f);
                if (foldAge > .73f && foldAge < 3.48f) Thought = "We passed this one.";
            }
            Trail(pos, motor, dt, look);
            if (rules.Active && pos.z>gateHome.z+1.5f && Stage==Passage.Released)
                rules.Retire();
            Listen = Mathf.MoveTowards(Listen, lookTime > 0 ? 1 : lampPulse * .61f, dt * 3.3f);
            if (Stage == Passage.Released)
            {
                releaseAge += dt;
                if (releaseAge < 2.6f) SetGate(Mathf.InverseLerp(.18f, 2.17f, releaseAge));
                if (releaseAge > .84f && !finalLight.activeSelf) finalLight.SetActive(true);
                // After the way clears the last footfall comes from beyond the doors.
                if (!lastSound && pos.z > exit.position.z - 2.34f)
                {
                    lastSound = true;
                    var ahead = exit.position + Vector3.forward * 1.12f;
                    Step(ahead, .52f);
                    gait.HearSound(ahead, 5f, .54f, scripted: true);
                }
                Complete |= pos.z >= exit.position.z;
            }

            // Extinguish the lamp behind him, never the one he is walking toward.
            if (extinguished < pools.Length && pos.z > pools[extinguished].transform.position.z + 2.32f)
            {
                bulbs[extinguished].enabled = false;
                extinguished++;
            }
            for (int i=0; i<pools.Length; i++)
            {
                if (rules.Active && pools[i]==rules.lamp) continue;
                float target = i < extinguished ? 0 : brightness[i] * (1-.82f*lampPulse);
                pools[i].intensity = Mathf.MoveTowards(pools[i].intensity,target,dt*6);
                bulbs[i].enabled = i >= extinguished && lampPulse < .72f;
            }
            return 0;
        }
    }
}
