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
        public bool AllFound => Found == treasures.Length;
        public bool Returned { get; private set; }
        public Light chairLamp;
        public AudioSource sounds;
        public AudioClip rustle, keySound;
        public bool HasKey { get; private set; }
        public int Found { get; private set; }
        public bool OnWatch => Found > 0;
        public string Prompt { get; private set; }
        public Vector3? PromptPoint { get; private set; }
        public string Thought { get; private set; }

        // Render the same layout through the two doorways. Only the central
        // room owns colliders, pickup logic and audio.
        Transform previews;
        Transform[] copies;

        readonly System.Random random = new System.Random();
        readonly int[] order = { 0, 1, 2 };
        Vector3 hidden, start;
        System.Action showRoom;
        Transform hand, taking;
        float memoryTime, pickup, age, lampFade;
        int selected;
        const float MemoryLength = 3.35f;

        public void Initialize(Animator model, DormitoryPass room, float length, System.Action refresh)
        {
            // The original chair and doll are one mesh. Its pivot is at the room
            // origin, so locate the seat by its existing collider, even when hidden.
            var chair = room.waitingChair.GetComponent<BoxCollider>();
            hidden = chair.transform.TransformPoint(chair.center) + new Vector3(.19f,-.014f,0);
            chairLamp.transform.position = hidden + new Vector3(.55f,.58f,.17f);
            showRoom = refresh;
            previews = new GameObject("Through the doors").transform;
            previews.SetParent(transform, false);
            copies = new Transform[(places.Length + treasures.Length) * 2];
            for (int i = 0; i < copies.Length; i++)
            {
                int slot = i / 2;
                Transform source = slot < places.Length ? places[slot].stand : treasures[slot - places.Length].toy;
                var copy = Instantiate(source, previews, true);
                if (copy.TryGetComponent<Collider>(out var barrier)) barrier.enabled = false;
                copies[i] = copy;
            }
            roomLength = length;
            hand = model.GetBoneTransform(HumanBodyBones.RightHand);
        }

        float roomLength;

        public void ShowPreviews(bool visible) => previews.gameObject.SetActive(visible);

        void Preview(int slot, Transform source)
        {
            copies[2*slot].position = source.position - roomLength * Vector3.forward;
            copies[2*slot+1].position = source.position + roomLength * Vector3.forward;
            copies[2*slot].gameObject.SetActive(true);
            copies[2*slot+1].gameObject.SetActive(true);
        }

        public void Restart()
        {
            gameObject.SetActive(true);
            HasKey = Returned = false;
            Found = 0;
            taking = null;
            memoryTime = pickup = age = lampFade = 0;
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
                item.taken = false;
                Preview(i, zone.stand);
                Preview(places.Length+order[i], item.toy);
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
            int slot = 2*(places.Length+selected);
            copies[slot].gameObject.SetActive(false);
            copies[slot+1].gameObject.SetActive(false);
            if (AllFound) showRoom();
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

        public void CrossThreshold(bool retracing)
        {
            if (!AllFound || HasKey) return;
            if (retracing)
            {
                Returned = false;
                chairLamp.intensity = lampFade = 0;
                return;
            }
            if (Returned) return;
            Returned = true;
            Play(hidden,rustle,.31f);
        }

        public bool Tick(Vector3 pos, Keyboard keys, TheoContact hands, bool standing,float dt)
        {
            Prompt = null;
            PromptPoint = null;
            age += dt;
            Animate(dt);
            memoryTime = Mathf.Max(0,memoryTime-dt);
            if (memoryTime == 0)
            {
                Thought = !AllFound || HasKey ? null : Returned
                    ? "I remember now. We hid the key under the doll on the chair."
                    : "The chair… It was here the last time I came through the door.";
            }
            lampFade = Mathf.MoveTowards(lampFade, Returned && !HasKey ? 1 : 0, dt * 1.3f);
            chairLamp.intensity = lampFade * (.47f+.06f*Mathf.Sin(age*2.4f));
            if (hands.Busy || memoryTime > 0) return false;
            bool use = standing && keys != null && keys.eKey.wasPressedThisFrame;
            bool Near(Vector3 p) => Mathf.Abs(pos.z-p.z) < .88f && pos.x-p.x > -.07f && pos.x-p.x < 2.18f;
            for (int i=0;i<treasures.Length;i++)
            {
                var item = treasures[i];
                if (item.taken) continue;
                Vector3 gap = pos - item.toy.position;
                // Approach the exposed face of the prop, including foreground luggage.
                if (gap.x*gap.x + gap.z*gap.z > .96f*.96f || Mathf.Abs(gap.z) > .72f) continue;
                float side = item.toy.position.x < -2f ? 1f : Mathf.Sign(gap.x);
                if (gap.x*side < -.12f) continue;
                var point = item.toy.position + new Vector3(.13f*side,.17f,0);
                PromptPoint = item.toy.position + Vector3.up*.47f;
                Prompt = standing ? "E    Pick up the " + item.label : "Stand to reach the " + item.label;
                if (use)
                {
                    selected = i;
                    hands.StartReach(point,Collect, approachSide: side);
                    return true;
                }
                return false;
            }
            if (Returned && !HasKey && Near(hidden))
            {
                PromptPoint = hidden + Vector3.up*.64f;
                Prompt = standing ? "E    Reach under the doll" : "Stand beside the chair";
                if (use)
                {
                    hands.StartReach(hidden, TakeKey, stepBack: new Vector3(.39f,0,.39f));
                    return true;
                }
            }
            else if (AllFound && !Returned) Prompt = "Go through either doorway.";
            else if (HasKey) Prompt = "The green trunk. The clasp is on the left.";
            else if (Found < treasures.Length && (Found > 0 || age > 4))
                Prompt = $"Find my things     {Found} / {treasures.Length}";
            return false;
        }
    }
}
