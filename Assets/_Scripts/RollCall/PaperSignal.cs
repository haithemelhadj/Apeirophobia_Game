using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // Crossing a doorway changes the room only after the player gets a reply.
    public sealed class PaperSignal : MonoBehaviour
    {
        public Transform bird, cord;
        public GameObject foldedNote;
        public Light glow;
        public Transform[] beds; // The three footboards, in corridor order.
        public enum Chapter { Sealed, Thread, Lowered, Carrying, Replied, Alone, Waiting, Present }
        public Chapter Stage { get; private set; }
        public bool Reading { get; private set; }
        public int Room => Stage >= Chapter.Alone ? 2 : 0;
        public bool Answered => Stage == Chapter.Present;
        public bool Carrying => Stage == Chapter.Carrying;
        public bool CanCatch => Stage == Chapter.Lowered && lowerTime >= .86f &&
            contact.UnderBird;
        public Vector3 Target => bird.position;
        public string Prompt { get; private set; }
        public string Thought => Time.time < expires ? thought : null;

        TheoContact contact;
        TheoGait gait;
        Transform coat, wrist;
        AudioSource sounds, railSource, moonSource;
        [Header("Dormitory sounds")]
        public AudioClip railTap, hollowTap, theoKnock, rustle;
        AudioClip breath;
        float enteredAt, waitedAt, answeredAt;
        bool called, lookedBack;
        Vector3 landing, threadStart, releasePoint;
        Quaternion releaseRotation;
        float offer;
        float lowerTime, expires, replyTime, carriedAt;
        string thought;
        int knocks, selectedBed;
        bool checkedPassage, approached;
        const int Moon = 1, Boards = 2;

        const float FirstKnock = .91f, SecondKnock = 2.24f;
        float ReplyAge => Time.time - replyTime;
        float SinceAnswer => Stage == Chapter.Replied && knocks == 2 ? ReplyAge - SecondKnock : 0;
        public bool NextRoomEmpty => Stage == Chapter.Replied && knocks == 2;
        public bool HoldClock => Room == 2 || (Stage == Chapter.Replied && ReplyAge < SecondKnock + 1.05f);
        public float Arrival => Stage == Chapter.Alone ? Mathf.SmoothStep(1, 0, (Time.time - enteredAt) / 1.45f) : 0;
        float WaitAge => Time.time - waitedAt;
        public const float KnockInterval = SecondKnock - FirstKnock;
        bool Listening => Stage == Chapter.Waiting && WaitAge < KnockInterval + 1.35f;
        public float LookForFriend => Stage == Chapter.Waiting ?
            Mathf.SmoothStep(0, 1, (WaitAge - .38f) / 1.04f) *
            Mathf.SmoothStep(1, 0, (WaitAge - 1.86f) / 1.1f) : 0;
        public float Daylight => Answered ? Mathf.SmoothStep(0, 1, (Time.time - answeredAt) / 2.5f) : 0;
        public float ListenWeight => Mathf.SmoothStep(0, 1, SinceAnswer / .87f)
            * (1 - Mathf.SmoothStep(0, 1, (SinceAnswer - 1.68f) / 1.32f));

        // The mobile over Theo's own bed moves once, after Theo turns toward it.
        public float MobileSway
        {
            get
            {
                float t = Mathf.Max(0, SinceAnswer - .56f);
                return 6.2f * Mathf.Sin(5.4f * t) * Mathf.Exp(-1.56f * t);
            }
        }

        public void Initialize(TheoContact interactions, Animator model, TheoGait pose)
        {
            contact = interactions;
            gait = pose;
            wrist = model.GetBoneTransform(HumanBodyBones.RightHand);
            coat = model.GetBoneTransform(HumanBodyBones.Chest);
            sounds = GetComponent<AudioSource>();
            landing = bird.position;
            threadStart = cord.position;
            breath = MakeBreath();
            railSource = BedSource(beds[Boards], railTap);
            moonSource = BedSource(beds[Moon], hollowTap);
        }

        AudioSource BedSource(Transform bed, AudioClip clip)
        {
            var source = bed.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.outputAudioMixerGroup = sounds.outputAudioMixerGroup;
            source.volume = sounds.volume * .87f;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            // The side camera carries the listener several metres off the floor.
            source.minDistance = 11;
            return source;
        }

        public void Restart()
        {
            called = lookedBack = false;
            railSource.Stop();
            moonSource.Stop();
            Stage = Chapter.Sealed;
            Reading = checkedPassage = approached = false;
            offer = lowerTime = expires = knocks = 0;
            thought = Prompt = null;
            bird.gameObject.SetActive(true);
            cord.gameObject.SetActive(true);
            foldedNote.SetActive(true);
            glow.enabled = true;
            UpdateBird();
        }

        void Say(string line, float seconds = 4f)
        {
            thought = line;
            expires = Time.time + seconds;
        }

        public void DrawerOpened()
        {
            if (Stage != Chapter.Sealed) return;
            Stage = Chapter.Thread;
            foldedNote.SetActive(false);
            sounds.PlayOneShot(rustle, .65f);
            Reading = true;
        }

        public void FreeThread()
        {
            if (Stage != Chapter.Thread) return;
            Stage = Chapter.Lowered;
            sounds.PlayOneShot(rustle, .48f);
            Say("The bird dropped. Now I need the trunk.");
        }

        public void SlippedThrough()
        {
            if (checkedPassage || Stage >= Chapter.Replied) return;
            checkedPassage = true;
            Say("We used to whisper here. Beside the boarded window.");
            sounds.PlayOneShot(theoKnock, .18f);
        }

        public void TakeBird()
        {
            if (!CanCatch) return;
            Stage = Chapter.Carrying;
            carriedAt = Time.time;
            cord.gameObject.SetActive(false);
            glow.enabled = false;
            sounds.PlayOneShot(rustle, .6f);
            Say("I used to fold these when I couldn’t speak.");
        }

        public void CrossThreshold()
        {
            if (Stage == Chapter.Replied)
            {
                Stage = Chapter.Alone;
                glow.enabled = false;
                bird.gameObject.SetActive(false);
                gait.Hesitate();
                enteredAt = Time.time;
                expires = 0;
            }
            else if (Stage == Chapter.Carrying) Say("Which window did they board up?");
            else if (Stage == Chapter.Sealed) Say("That green trunk again. My scarf thread is caught in it.");
            else if (Stage == Chapter.Lowered) Say("I could reach it if I stood on the trunk.");
            else if (Stage == Chapter.Alone || Stage == Chapter.Waiting) Say("Twenty-one?", 2.6f);
        }

        public void Offer(float amount) => offer = amount;

        public void TouchBed()
        {
            if (Stage == Chapter.Alone && selectedBed == Moon)
            {
                // His half of the signal. Leave the other child's beat empty.
                Stage = Chapter.Waiting;
                waitedAt = Time.time;
                expires = 0;
                moonSource.PlayOneShot(theoKnock, .88f);
                return;
            }
            if (!Carrying) return;
            if (selectedBed != Boards)
            {
                sounds.PlayOneShot(theoKnock, .33f);
                Say(selectedBed == Moon ? "That crescent is mine. I slept here." :
                    "No reply. This window still opens.");
                return;
            }
            releasePoint = bird.position;
            releaseRotation = bird.rotation;
            Stage = Chapter.Replied;
            knocks = 0;
            replyTime = Time.time;
            glow.enabled = true;
            sounds.PlayOneShot(rustle, .65f);
            expires = 0;
        }

        public void DrawBreath()
        {
            if (Stage == Chapter.Waiting) sounds.PlayOneShot(breath, .42f);
        }

        public void GiveName() => Say("Theo Schulz.", 1.18f);

        public void Answer()
        {
            if (Stage != Chapter.Waiting) return;
            Stage = Chapter.Present;
            answeredAt = Time.time;
            Say("Present.", 2.5f);
        }

        public void Tick(float dt)
        {
            if (Reading) return;
            if (Stage == Chapter.Lowered) lowerTime += dt;
            if (Stage == Chapter.Alone && !called && Time.time - enteredAt > 1.5f &&
                Mathf.Abs(transform.position.z - beds[Moon].position.z) < 4.5f)
            {
                called = true;
                Say("Twenty-one?", 2.85f);
            }
            if (Stage == Chapter.Waiting && !lookedBack && WaitAge > KnockInterval - .46f)
            {
                lookedBack = true;
                // Aim the listening pose at the gap. Neither bed actually replies.
                if (!contact.Busy) gait.HearSound(beds[Boards].position, 7f, .06f, scripted: true);
            }
            if (Stage != Chapter.Replied || knocks >= 2) return;
            if (knocks == 0 && ReplyAge >= FirstKnock)
            {
                railSource.Play();
                gait.HearSound(beds[Boards].position, 5f, .32f, scripted: true);
                knocks = 1;
            }
            else if (knocks == 1 && ReplyAge >= SecondKnock)
            {
                moonSource.Play();
                gait.HearSound(beds[Moon].position, 12f, .73f, scripted: true);
                knocks = 2;
            }
        }

        public bool HandleNote(Keyboard keys)
        {
            Prompt = null;
            if (Reading)
            {
                if (keys != null && (keys.eKey.wasPressedThisFrame || keys.nKey.wasPressedThisFrame ||
                    keys.escapeKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame))
                {
                    Reading = false;
                    sounds.PlayOneShot(rustle, .43f);
                    if (!approached) Say("Red thread on the footboards. I remember this game.", 3.2f);
                    approached = true;
                }
                return true;
            }
            if (Stage != Chapter.Sealed && (Stage != Chapter.Replied || knocks == 2) && !Listening && !Answered && !contact.Busy && keys != null && keys.nKey.wasPressedThisFrame)
            {
                Reading = true;
                return true;
            }
            return false;
        }

        public bool TryBed(Keyboard keys)
        {
            if (!Carrying && Stage != Chapter.Alone && Stage != Chapter.Waiting) return false;
            if (Listening) return false;
            for (int i = 0; i < beds.Length; i++)
            {
                if (!Carrying && i != Moon) continue;
                Vector3 offset = transform.position - beds[i].position;
                if (offset.x < 0 || offset.x > 1.48f || Mathf.Abs(offset.z) > 1.04f) continue;
                Prompt = Carrying ? "E    Offer the bird" : Stage == Chapter.Alone ? "E    Knock once" : "E    Answer";
                if (keys == null || !keys.eKey.wasPressedThisFrame) return false;
                selectedBed = i;
                contact.StartBed(beds[i].position, Stage == Chapter.Waiting);
                return true;
            }
            return false;
        }

        public string Hint()
        {
            Vector3 here = transform.position;
            if (Stage == Chapter.Present) return Thought == null ? "Walk into the light." : null;
            if (Stage == Chapter.Replied)
                return SinceAnswer >= 3.1f ? "Through the doorway. One more time." : null;
            if (Stage == Chapter.Alone || Stage == Chapter.Waiting)
                return Time.time - enteredAt > 14f && !Listening && Thought == null ? "My bed. The one with the moon." : null;
            if (Stage == Chapter.Thread || Stage == Chapter.Carrying) return "N    Read the note";
            if (Stage == Chapter.Lowered && CanCatch) return "I can reach it from the lid.";
            if (Stage == Chapter.Lowered) return lowerTime < 19f ? "N    Read the note" : "If I could get the trunk underneath it…      N    Note";
            if (here.z > 4.2f && here.z < 8.6f) return "My thread. It’s caught in the green trunk.";
            return null;
        }

        void LateUpdate() => UpdateBird();

        void UpdateBird()
        {
            float t = Time.time;
            if (Stage <= Chapter.Lowered)
            {
                float drop = Stage <= Chapter.Thread ? 0 : Mathf.SmoothStep(0, 1, lowerTime / .86f);
                Vector3 offset = Vector3.up * ((1 - drop) * .88f + .015f * Mathf.Sin(t * 2.1f));
                cord.position = threadStart + offset;
                bird.position = landing + offset;
                bird.rotation = Quaternion.Euler(8 * Mathf.Sin(t * 2.1f), 19 * Mathf.Sin(t * 1.3f), -4);
                bird.localScale = Vector3.one;
            }
            else if (Carrying)
            {
                float blend = Mathf.SmoothStep(0, 1, (t - carriedAt) / .38f);
                Vector3 pocket = coat.position + coat.rotation * new Vector3(.097f, .015f, .102f);
                Vector3 hand = wrist.position + new Vector3(-.025f, .065f, .045f);
                bird.position = Vector3.Lerp(Vector3.Lerp(landing, pocket, blend), hand, offer);
                bird.localScale = Vector3.one * Mathf.Lerp(1f, .65f + .18f * offer, blend);
                bird.rotation = Quaternion.Slerp(coat.rotation * Quaternion.Euler(-8, 56, 8),
                    Quaternion.Euler(-12, -24, 3), offer);
            }
            else if (Stage == Chapter.Replied)
            {
                // The rail is behind the number plate. Keep the folds visible beside Theo.
                Vector3 rail = beds[Boards].position + new Vector3(-.12f, .163f, .37f);
                float settle = Mathf.SmoothStep(0, 1, (t - replyTime) / .31f);
                bird.position = Vector3.Lerp(releasePoint, rail, settle)
                    + Vector3.up * (.043f * Mathf.Sin(settle * Mathf.PI));
                float tap = Mathf.Max(0, ReplyAge - FirstKnock);
                float tremor = 8f * Mathf.Sin(tap * 32) * Mathf.Exp(-tap * 9);
                bird.rotation = Quaternion.Slerp(releaseRotation, Quaternion.Euler(tremor, -31, 0), settle);
                bird.localScale = Vector3.one * .83f;
            }
            if (!glow.enabled) return;
            glow.transform.position = bird.position + new Vector3(.14f,.14f,-.13f);
            glow.intensity = Stage == Chapter.Replied
                ? .08f + (knocks == 1 ? .11f * Mathf.Exp(-9 * (ReplyAge - FirstKnock)) : 0)
                : .11f;
        }

        // A short intake, a catch, then air released around the scarf.
        static AudioClip MakeBreath()
        {
            const int rate = 44100;
            var samples = new float[rate * 3];
            var noise = new System.Random(21);
            float air = 0, low = 0;
            for (int i = 0; i < samples.Length; ++i)
            {
                float t = i / (float)rate;
                float inhale = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .76f));
                float exhale = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 1.74f) / 1.17f));
                air += (.22f + inhale * .1f) * ((float)noise.NextDouble() * 2 - 1 - air);
                low += .09f * (air - low);
                float catchBreath = 1 - .52f * Mathf.Exp(-58 * Mathf.Abs(t - .39f));
                samples[i] = (air - low) * (.19f * inhale * catchBreath + .11f * exhale * exhale);
            }
            var clip = AudioClip.Create("Taking a breath", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (railSource) Destroy(railSource);
            if (moonSource) Destroy(moonSource);
            if (breath) Destroy(breath);
        }
    }
}
