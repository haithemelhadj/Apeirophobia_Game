using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    public sealed class DormitoryKeepsakes : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Keepsake
        {
            public string label;
            public string memory;
            public Transform toy;
            public Light warmth;
            public AudioClip touch;
            [System.NonSerialized] public bool taken;
        }

        [System.Serializable]
        public sealed class HidingPlace
        {
            public Transform stand;
            public Transform[] spots;
        }

        public Keepsake[] treasures;
        public HidingPlace[] places;
        public Transform key;
        public bool Remembered { get; private set; }
        public Light chairLamp;
        public AudioSource sounds;
        public AudioClip rustle, keySound;
        public bool HasKey { get; private set; }
        public int Found { get; private set; }
        public bool OnWatch => Found > 0;
        public string Prompt { get; private set; }
        public string Thought { get; private set; }

        readonly System.Random random = new System.Random();
        readonly int[] order = { 0, 1, 2 };
        Vector3 hidden, start;
        System.Action showRoom;
        Transform hand, taking;
        float memoryTime, pickup, age;
        int selected;
        const float MemoryLength = 3.35f;

        public void Initialize(Animator model, DormitoryPass room, System.Action refresh)
        {
            // The original chair and doll are one mesh. Its pivot is at the room
            // origin, so locate the seat by its existing collider, even when hidden.
            var chair = room.waitingChair.GetComponent<BoxCollider>();
            hidden = chair.transform.TransformPoint(chair.center) + new Vector3(.19f,-.014f,0);
            chairLamp.transform.position = hidden + new Vector3(.55f,.58f,.17f);
            showRoom = refresh;
            hand = model.GetBoneTransform(HumanBodyBones.RightHand);
        }

        public void Restart()
        {
            gameObject.SetActive(true);
            HasKey = Remembered = false;
            Found = 0;
            taking = null;
            memoryTime = pickup = age = 0;
            Prompt = Thought = null;
            sounds.Stop();
            key.position = hidden;
            key.localScale = Vector3.one;
            key.gameObject.SetActive(false);
            chairLamp.intensity = 0;
            // Draw once per run. One reachable spot in each part of the room
            // keeps the return trip stable even if Theo wraps or gets caught.
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = random.Next(i+1);
                (order[i],order[j]) = (order[j],order[i]);
            }
            for (int i = 0; i < places.Length; i++)
            {
                var zone = places[i];
                var item = treasures[order[i]];
                var spot = zone.spots[random.Next(zone.spots.Length)];
                zone.stand.position = spot.position;
                item.toy.position = spot.position + Vector3.up*.416f;
                item.toy.localScale = Vector3.one;
                item.toy.gameObject.SetActive(true);
                item.warmth.transform.position = item.toy.position + new Vector3(.31f,.36f,0);
                item.warmth.enabled = true;
                item.taken = false;
            }
        }

        void Play(Vector3 point,AudioClip clip,float level)
        {
            sounds.transform.position = point;
            sounds.PlayOneShot(clip,level);
        }

        void Pocket(Transform prop)
        {
            taking = prop;
            start = prop.position;
            pickup = 0;
        }

        void Collect()
        {
            var item = treasures[selected];
            if (item.taken) return;
            item.taken = true;
            Found++;
            item.warmth.enabled = false;
            Pocket(item.toy);
            Play(start,item.touch,.33f);
            Thought = item.memory;
            memoryTime = MemoryLength;
        }

        void TakeKey()
        {
            HasKey = true;
            key.gameObject.SetActive(true);
            Pocket(key);
            Play(start,keySound,.52f);
            Thought = "Still there. The key to my green trunk.";
            memoryTime = MemoryLength;
        }

        void Animate(float dt)
        {
            if (taking)
            {
                pickup = Mathf.Min(1,pickup+dt/(taking == key ? .67f : .39f));
                taking.position = Vector3.Lerp(start,hand.position,pickup) + Vector3.up*(.084f*Mathf.Sin(pickup*Mathf.PI));
                taking.localScale = Vector3.one * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.27f,1,pickup)));
                if (pickup >= 1)
                {
                    taking.gameObject.SetActive(false);
                    taking = null;
                }
            }
        }

        public bool Tick(Vector3 pos, Keyboard keys, TheoContact hands, bool standing,float dt)
        {
            Prompt = null;
            age += dt;
            Animate(dt);
            memoryTime = Mathf.Max(0,memoryTime-dt);
            if (memoryTime == 0)
            {
                Thought = null;
                if (Found == treasures.Length && !Remembered)
                {
                    Remembered = true;
                    showRoom();
                    Play(hidden,rustle,.31f);
                }
                if (Remembered && !HasKey) Thought = "I remember now. We hid the key under the doll on the chair.";
            }
            chairLamp.intensity = Remembered && !HasKey ? .47f+.06f*Mathf.Sin(age*2.4f) : 0;
            if (hands.Busy || memoryTime > 0) return false;
            bool use = standing && keys != null && keys.eKey.wasPressedThisFrame;
            bool Near(Vector3 p) => Mathf.Abs(pos.z-p.z) < .88f && pos.x-p.x > -.07f && pos.x-p.x < 2.18f;
            for (int i=0;i<treasures.Length;i++)
            {
                var item = treasures[i];
                if (item.taken) continue;
                item.warmth.intensity = .25f + .04f*Mathf.Sin(2*age+i);
                var point = item.toy.position + new Vector3(.13f,.17f,0);
                if (!Near(point)) continue;
                Prompt = standing ? "E    Pick up the " + item.label : "Stand to reach the " + item.label;
                if (use)
                {
                    selected = i;
                    hands.StartReach(point,Collect);
                    return true;
                }
                return false;
            }
            if (Remembered && !HasKey && Near(hidden))
            {
                Prompt = standing ? "E    Reach under the doll" : "Stand beside the chair";
                if (use)
                {
                    hands.StartReach(hidden, TakeKey, stepBack: new Vector3(.39f,0,.39f));
                    return true;
                }
            }
            else if (HasKey) Prompt = "The green trunk. The clasp is on the left.";
            else if (Found < treasures.Length && (Found > 0 || age > 4))
                Prompt = $"Find my things     {Found} / {treasures.Length}";
            return false;
        }
    }
}
