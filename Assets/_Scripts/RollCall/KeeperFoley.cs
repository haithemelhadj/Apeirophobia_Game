using UnityEngine;

namespace Apeirophobia.RollCall
{
    // Panning follows the camera, distance follows Theo. In side view the
    // listener can sit eight metres away even during a grab.
    public sealed class KeeperFoley : MonoBehaviour
    {
        public AudioSource feet, belt, lungs, fabric;
        public AudioClip[] treads, keys;
        public AudioClip coat, intake, pant, release, sigh;
        public Transform view;
        public float Gain { get; private set; }

        float keyDelay, clothDelay, breathDelay, rest;
        int bootIndex, keyIndex;
        readonly System.Random random = new System.Random();

        float Vary(float min,float max) => Mathf.Lerp(min,max,(float)random.NextDouble());

        AudioClip Pick(AudioClip[] clips,ref int last)
        {
            last = (last+random.Next(1,clips.Length))%clips.Length;
            return clips[last];
        }

        public void ResetSounds()
        {
            feet.Stop();
            belt.Stop();
            lungs.Stop();
            fabric.Stop();
            keyDelay = .55f;
            clothDelay = breathDelay = 0;
            rest = Vary(6,11);
            Gain = 0;
        }

        void Mix(AudioSource source,float pan)
        {
            source.volume = Gain;
            source.panStereo = pan;
        }

        public void Tick(Vector3 theo,float dt,bool quiet)
        {
            Vector3 delta = transform.position-theo;
            Gain = Mathf.SmoothStep(1,0,Mathf.InverseLerp(.75f,7.25f,delta.magnitude));
            float pan = Mathf.Clamp(Vector3.Dot(view.right,delta)/3.45f,-.82f,.82f);
            Mix(feet,pan);
            Mix(belt,pan);
            Mix(lungs,pan*.83f);
            Mix(fabric,pan);
            keyDelay -= dt;
            breathDelay -= dt;
            clothDelay -= dt;
            rest -= dt;
            if (rest<=0 && quiet && !lungs.isPlaying)
            {
                Breath(release,.118f);
                rest = Vary(8,15);
            }
        }

        void Breath(AudioClip clip,float level)
        {
            if (breathDelay>0) return;
            lungs.pitch = Vary(.81f,.93f);
            lungs.clip = clip;
            lungs.volume = Gain;
            lungs.PlayOneShot(clip,level);
            breathDelay = clip.length/lungs.pitch;
            rest = Vary(7,13);
        }

        public void React(Librarian.Behaviour next)
        {
            switch (next)
            {
                case Librarian.Behaviour.Suspicious:
                    if (!lungs.isPlaying || lungs.clip==release)
                    {
                        lungs.Stop();
                        breathDelay = 0;
                        Breath(intake,.31f);
                    }
                    break;
                case Librarian.Behaviour.Bracing:
                    Cloth(.32f);
                    break;
                case Librarian.Behaviour.Chasing:
                    Breath(pant,.22f);
                    break;
                case Librarian.Behaviour.Winded:
                    lungs.Stop();
                    breathDelay = 0;
                    Breath(sigh,.24f);
                    break;
                case Librarian.Behaviour.Seizing:
                    Cloth(.58f);
                    break;
                case Librarian.Behaviour.Returning:
                    if (!lungs.isPlaying) Breath(release,.15f);
                    break;
            }
        }

        public void Cloth(float level)
        {
            if (clothDelay>0) return;
            fabric.pitch = Vary(.67f,.9f);
            fabric.PlayOneShot(coat,level);
            clothDelay = 1.28f;
        }

        public void Step(bool chasing,bool pivot)
        {
            feet.pitch = Vary(.86f,.985f);
            feet.PlayOneShot(Pick(treads,ref bootIndex),Vary(.89f,1)*(pivot ? .27f : chasing ? .86f : .63f));
            if (keyDelay<=0)
            {
                belt.pitch = Vary(.75f,1.04f);
                belt.PlayOneShot(Pick(keys,ref keyIndex),chasing ? .36f : .24f);
                keyDelay = chasing ? Vary(.6f,1.1f) : Vary(1.6f,3.7f);
            }
            if (chasing) Breath(pant,.19f);
        }
    }
}
