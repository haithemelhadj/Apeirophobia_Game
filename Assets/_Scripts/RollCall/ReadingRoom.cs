using UnityEngine;

namespace Apeirophobia.RollCall
{
    // The reply crosses from bed 021 to 023 in the same time as in the ward.
    public sealed class ReadingRoom : MonoBehaviour
    {
        public Transform chairRail, bird, leftFlame, rightFlame;
        public Light leftCandle, rightCandle, chairGlow, doorLight;
        public GameObject doorCrack;
        public AudioClip draft, scrape;

        LibraryThreshold library;
        PaperSignal signal;
        TheoGait gait;
        AudioSource left, right, air;
        Vector3 chairHome, flameSize;
        float strength, wax, elapsed, presence, opening;

        public void SetDoorOpening(float fraction) => opening = fraction;
        int knocks;
        bool sliding, turned, exiting;

        public bool CanReply => knocks == 2 && elapsed >= 3.8f;
        public bool NeedsChairHint => elapsed > 7.8f;
        public bool CanRead => elapsed > 1.62f;
        public bool CanLeave => turned && elapsed >= 5.6f;
        public bool PageTurned => turned;
        public Transform Focus => library.Stage == LibraryThreshold.Chapter.Open && knocks == 2
            ? chairRail : library.Stage == LibraryThreshold.Chapter.Answered ? library.table : null;

        public void Initialize(LibraryThreshold owner, PaperSignal dorm, TheoGait pose)
        {
            library = owner;
            signal = dorm;
            gait = pose;
            chairHome = library.emptyChair.position;
            strength = library.readingLamp.intensity;
            wax = leftCandle.intensity;
            flameSize = leftFlame.localScale;
            left = Source(leftCandle.transform);
            right = Source(chairRail);
            air = Source(library.table);
            air.clip = draft;
            air.loop = true;
        }

        AudioSource Source(Transform anchor)
        {
            var audio = anchor.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.dopplerLevel = 0;
            audio.spatialBlend = .82f;
            audio.minDistance = 10;
            audio.maxDistance = 28;
            audio.outputAudioMixerGroup = signal.GetComponent<AudioSource>().outputAudioMixerGroup;
            return audio;
        }

        public void ResetRoom()
        {
            left.Stop();
            right.Stop();
            air.Stop();
            opening = air.volume = presence = elapsed = 0;
            sliding = turned = exiting = false;
            knocks = 0;
            bird.gameObject.SetActive(false);
            library.emptyChair.position = chairHome;
            library.leaf.localRotation = Quaternion.identity;
            library.readingLamp.intensity = strength;
            chairGlow.intensity = doorLight.intensity = 0;
            doorCrack.SetActive(false);
            Flame(leftFlame, leftCandle, 1);
            Flame(rightFlame, rightCandle, 1);
        }

        public void Enter()
        {
            if (!air.isPlaying) air.Play();
        }

        public void OpenBook()
        {
            elapsed = 0;
        }

        public void Tap()
        {
            right.pitch = .96f;
            right.PlayOneShot(signal.theoKnock, .72f);
        }

        public void Answer()
        {
            elapsed = 0;
            right.PlayOneShot(signal.rustle, .36f);
            bird.gameObject.SetActive(true);
        }

        public void Read()
        {
            elapsed = 0;
        }

        static float Ease(float t, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));

        void Flame(Transform wick, Light candle, float brightness)
        {
            wick.localScale = flameSize * brightness;
            candle.intensity = wax * brightness;
        }

        void Knock(AudioSource source, AudioClip clip, float pitch)
        {
            source.pitch = pitch;
            source.PlayOneShot(clip, .58f);
            gait.HearSound(source.transform.position, 6f, .53f, scripted: true);
        }

        public void Tick(Vector3 player, float dt)
        {
            var stage = library.Stage;
            float distance = Vector3.Distance(player, library.table.position);
            bool nearby = distance < 4.1f;
            bool listening = stage == LibraryThreshold.Chapter.Open;
            bool answered = stage == LibraryThreshold.Chapter.Answered;
            bool read = stage == LibraryThreshold.Chapter.Read;
            // Walking away suspends the question. The player can always come back to it.
            if ((listening && nearby) || answered || read) elapsed += dt;
            float hush = listening ? Ease(elapsed, .15f, 1) : read ? Ease(elapsed, 1, 3) : 0;
            presence = Mathf.MoveTowards(presence, Ease(player.z, 17.8f, 25f) * (1 - .63f * Ease(player.z, 36f, 46f)), dt);
            air.volume = Mathf.MoveTowards(air.volume, presence * (.19f - hush * .17f), dt * .29f);

            if (listening)
            {
                if (knocks == 0 && elapsed >= 1.32f)
                {
                    knocks = 1;
                    Knock(left, signal.railTap, .92f);
                }
                else if (knocks == 1 && elapsed >= 1.32f + PaperSignal.KnockInterval)
                {
                    knocks = 2;
                    Knock(right, signal.hollowTap, .97f);
                }
                if (!sliding && elapsed >= 2.88f && knocks == 2)
                {
                    sliding = true;
                    right.PlayOneShot(scrape, .36f);
                }
            }

            float pull = listening ? Ease(elapsed, 2.94f, 3.86f) : answered || read ? 1 : 0;
            if (read)
            {
                if (!exiting && elapsed > 1.42f)
                {
                    exiting = true;
                    right.pitch = .81f;
                    right.PlayOneShot(scrape, .26f);
                }
                pull *= 1 - Ease(elapsed, 1.52f, 2.85f);
                if (!turned && elapsed >= 3.18f)
                {
                    turned = true;
                    left.PlayOneShot(signal.rustle, .55f);
                    gait.HearSound(library.table.position, 6f, .5f, scripted: true);
                }
                library.leaf.localRotation = Quaternion.Euler(-178 * Ease(elapsed, 3.18f, 4.3f), 0, 0);
                float light = Ease(elapsed, 4.55f, 5.9f);
                doorLight.intensity = 1.37f * light * (1 - opening);
                bool showCrack = light > .12f && opening < .1f;
                if (doorCrack.activeSelf != showCrack) doorCrack.SetActive(showCrack);
            }

            library.emptyChair.position = chairHome + Vector3.forward * (.29f * pull);
            float flicker = .96f + .036f * Mathf.Sin(Time.time * 8) + .019f * Mathf.Sin(Time.time * 13);
            float first = knocks < 1 ? 1 : read ? Ease(elapsed, 3.22f, 3.9f) : 0;
            float second = knocks < 2 ? 1 : answered ? Ease(elapsed, .18f, 1.22f) : read ? 1 : 0;
            Flame(leftFlame, leftCandle, first * flicker);
            Flame(rightFlame, rightCandle, second * (1.91f - flicker));
            chairGlow.intensity = pull * (.53f + .03f * Mathf.Sin(Time.time * 3));
            library.readingLamp.intensity = strength * (.23f + .385f * (first + second));
        }
    }
}
