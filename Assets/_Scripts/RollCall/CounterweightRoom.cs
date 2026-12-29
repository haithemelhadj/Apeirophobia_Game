using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // Both treadles are reachable. Either one can be entrusted to the listener.
    public sealed class CounterweightRoom : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Station
        {
            public Transform pad, brass, weight;
            public Light lamp;
            public Renderer bulb;
            public AudioSource voice;
            [System.NonSerialized] public float pressure;
            [System.NonSerialized] public Vector3 rest, raised;
        }

        public Station[] stations;
        public Transform[] leaves;
        public GameObject entranceStop, gateStop;
        public Renderer[] cutaway, shafts;
        public Transform chair, note, exit;
        public Light readingLight;
        public AudioSource machinery, chairSound;
        public AudioClip runners, catchClip, chairSlide;
        public enum Passage { Outside, Alone, Calling, Waiting, Together, Through }
        public Passage Stage { get; private set; }
        public string Prompt { get; private set; }
        public Vector3? PromptPoint { get; private set; }
        public string Message => readTime > 0 ? "“You said you’d wait for me.”     021" : null;
        public bool Finished { get; private set; }

        PaperSignal signal;
        TheoGait gait;
        TheoFoley.Contact shoe;
        int held, target;
        float entry, age, crossing, readTime, away, atGate;
        bool side, answered, settled, read;
        Vector3 home;

        public void Initialize(TheoGait pose, PaperSignal paper)
        {
            gait = pose;
            signal = paper;
            home = chair.position;
            foreach (var station in stations)
            {
                station.rest = station.pad.position;
                station.raised = station.weight.position;
            }
            gait.Foley.Planted += Remember;
        }

        void OnDestroy()
        {
            if (gait && gait.Foley) gait.Foley.Planted -= Remember;
        }

        void Remember(TheoFoley.Contact contact)
        {
            if (Stage == Passage.Alone) shoe = contact;
        }

        public void SetView(bool fromSide)
        {
            side = fromSide;
            foreach (var part in cutaway) part.forceRenderingOff = side;
            foreach (var part in shafts) part.forceRenderingOff = !side;
            leaves[1].GetComponent<Renderer>().forceRenderingOff = side && !entranceStop.activeSelf;
            leaves[3].GetComponent<Renderer>().forceRenderingOff = side && !gateStop.activeSelf;
        }

        public void ResetRoom()
        {
            Stage = Passage.Outside;
            Prompt = null;
            Finished = answered = settled = read = false;
            target = held = -1;
            shoe = default;
            entry = age = crossing = readTime = away = atGate = 0;
            chair.position = home;
            readingLight.intensity = .14f;
            machinery.Stop();
            chairSound.Stop();
            Door(0, entranceStop, 0);
            Door(2, gateStop, 0);
            foreach (var station in stations)
            {
                station.voice.Stop();
                station.voice.pitch = 1;
                station.pressure = 0;
                Weigh(station, false, 0);
            }
        }

        void Door(int index, GameObject stop, float fraction)
        {
            float slide = Mathf.SmoothStep(0,1.82f,fraction);
            Vector3 middle = stop.transform.position;
            middle.y = 0;
            leaves[index].position = middle - Vector3.right * slide;
            leaves[index+1].position = middle + Vector3.right * slide;
            bool closed = fraction < .89f;
            if (stop.activeSelf != closed) stop.SetActive(closed);
            leaves[index+1].GetComponent<Renderer>().forceRenderingOff = side && !closed;
        }

        static void Weigh(Station station, bool down, float dt)
        {
            float last = station.pressure;
            float t = Mathf.MoveTowards(last,down ? 1 : 0,dt * 4.2f);
            station.pressure = t;
            station.pad.position = station.rest - Vector3.up * (.038f * t);
            station.weight.position = station.raised - Vector3.up * (1.53f * t);
            station.bulb.enabled = t > .56f;
            station.lamp.intensity = .11f + 1.13f * t;
        }

        void Slide(Transform door)
        {
            machinery.transform.position = door.position + Vector3.up;
            machinery.PlayOneShot(runners,.32f);
        }

        // The knuckle contact, not the key press, starts the familiar interval.
        void Knock()
        {
            held = target;
            Stage = Passage.Calling;
            stations[held].voice.PlayOneShot(signal.theoKnock,.67f);
            age = 0;
        }

        void Read()
        {
            read = true;
            readTime = 4.4f;
            chairSound.PlayOneShot(signal.rustle,.33f);
        }

        public bool Tick(Vector3 pos, Keyboard keys, TheoContact hands, bool available, float dt)
        {
            Prompt = null;
            PromptPoint = null;
            if (Stage == Passage.Outside)
            {
                if (pos.z < entranceStop.transform.position.z - 2.14f) return false;
                Stage = Passage.Alone;
                Slide(entranceStop.transform);
            }
            entry += dt;
            Door(0, entranceStop, entry / 1.45f);
            readTime = Mathf.Max(0,readTime - dt);
            bool use = available && keys != null && keys.eKey.wasPressedThisFrame;
            int standing = -1;
            for (int i = 0; i < stations.Length; i++)
            {
                Vector3 delta = pos - stations[i].rest;
                if (Mathf.Abs(delta.z) < .66f && Mathf.Abs(delta.x) < 1.24f) standing = i;
            }
            if (Stage == Passage.Alone)
            {
                atGate = Mathf.Abs(pos.z - gateStop.transform.position.z) < 1.5f ? atGate + dt : 0;
                if (atGate > 1.6f) Prompt = "I can’t stand on both.";
                if (standing >= 0 && available)
                {
                    PromptPoint = stations[standing].brass.position;
                    Prompt = "E    Knock";
                    if (use)
                    {
                        target = standing;
                        hands.StartReach(stations[target].brass.position, Knock);
                        Prompt = null;
                        return true;
                    }
                }
            }
            if (Stage == Passage.Calling && (age += dt) >= PaperSignal.KnockInterval)
            {
                Stage = Passage.Waiting;
                var here = stations[held];
                here.voice.PlayOneShot(signal.theoKnock,.44f);
                gait.HearSound(here.brass.position,4f,.42f,scripted:true);
            }
            if (Stage == Passage.Waiting && standing != held && !answered)
            {
                // Release the board for a fraction before a familiar shoe catches it.
                away += dt;
                if (away >= .31f)
                {
                    answered = true;
                    var voice = stations[held].voice;
                    if (shoe.clip)
                    {
                        voice.pitch = shoe.pitch;
                        voice.PlayOneShot(shoe.clip,shoe.level * .91f);
                    }
                    gait.HearSound(stations[held].pad.position,6f,.34f,scripted:true);
                }
            }
            bool both = true;
            for (int i = 0; i < stations.Length; i++)
            {
                var station = stations[i];
                bool pressed = standing == i || (answered && held == i && Stage != Passage.Through);
                float before = station.pressure;
                Weigh(station,pressed,dt);
                if (before < .8f && station.pressure >= .8f) station.voice.PlayOneShot(catchClip,.27f);
                both &= station.pressure >= .97f;
            }
            if (Stage == Passage.Waiting && both)
            {
                Stage = Passage.Together;
                Slide(gateStop.transform);
            }
            if (Stage == Passage.Together)
            {
                crossing += dt;
                Door(2,gateStop,crossing / 1.84f);
                if (!gateStop.activeSelf && pos.z > gateStop.transform.position.z + .84f)
                {
                    Stage = Passage.Through;
                    stations[held].voice.PlayOneShot(catchClip,.42f);
                    age = 0;
                }
            }
            if (Stage != Passage.Through) return false;
            Door(2,gateStop,1);
            if (pos.z > home.z - 3.34f && !settled)
            {
                settled = true;
                chairSound.PlayOneShot(chairSlide,.37f);
                gait.HearSound(home,6f,.46f,scripted:true);
            }
            if (settled)
            {
                age += dt;
                float pull = Mathf.SmoothStep(0,1,age / 1.24f);
                chair.position = home + Vector3.right * (.42f * pull);
                readingLight.intensity = .14f + pull * .98f;
                if (available && age > 1.24f && Mathf.Abs(pos.z - note.position.z) < .92f && readTime == 0)
                {
                    PromptPoint = note.position + Vector3.up*.14f;
                    Prompt = read ? "E    Read again" : "E    Read the slip";
                    if (use)
                    {
                        hands.StartReach(note.position,Read);
                        Prompt = null;
                        return true;
                    }
                }
            }
            Finished = pos.z >= exit.position.z;
            return false;
        }
    }
}
