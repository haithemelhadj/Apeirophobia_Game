using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The clock end of the dormitory opens into the stacks in the same world.
    public sealed class LibraryThreshold : MonoBehaviour
    {
        public ReadingRoom readingRoom;
        public LibraryRoutes routes;
        public bool Inspecting => Reading || routes.Reading || routes.Dialling;
        public GameObject aisle;
        public Transform desk, shelf, table, end;
        public Transform book, lamp, emptyChair, leaf;
        public GameObject spread;
        public Light readingLamp, threadLight;
        public Renderer[] foreground;
        public AudioClip catchSound;
        public AudioSource marble;
        public LanternKeeper keeper;
        public KeeperRules rules;
        public NightShift shift;
        public Librarian Watchman { get; private set; }
        public enum Chapter { OnShelf, Carrying, Open, Answered, Read }
        public Chapter Stage { get; private set; }
        public bool Reading { get; private set; }
        public bool Returning { get; private set; }
        public string Prompt { get; private set; }
        public Vector3? PromptPoint { get; private set; }
        public string Memory => Time.time < until ? memory : null;
        public float Exposure => Watchman.Exposure;
        public float Darkness => Returning ? Mathf.Clamp01(1.6f - (Time.time-caughtAt)*1.9f) : 0;

        enum Interaction { None, Card, Collect, Place, Reply, Page, Strip, Lock }
        Interaction reaching;
        Transform chest, hand;
        Vector3 bookHome, from;
        Quaternion closed;
        FoldedLetter slip;
        AudioSource sounds;
        AudioClip rustle;
        bool noticed, checkedCard, warned, otherPage;
        string memory;
        float until, caughtAt, movedAt;

        public void Initialize(Font lettering, Font print, PaperSignal signal, TheoGait gait, Animator model)
        {
            slip = new FoldedLetter(lettering,print,true);
            sounds = gameObject.AddComponent<AudioSource>();
            sounds.playOnAwake = false;
            rustle = signal.rustle;
            readingRoom.Initialize(this, signal, gait);
            hand = model.GetBoneTransform(HumanBodyBones.RightHand);
            shift.Initialize(hand);
            Watchman = new Librarian(this,gait,hand);
            chest = model.GetBoneTransform(HumanBodyBones.Chest);
            bookHome = book.position;
            closed = book.rotation;
        }

        public void SetView(bool side)
        {
            routes.SetView(side);
            foreach (var item in foreground) item.forceRenderingOff=side;
        }

        public void ResetAisle(DormitoryPass next)
        {
            next.theoBed.parent.gameObject.SetActive(true);
            next.paperBirds.gameObject.SetActive(true);
            aisle.SetActive(false);
            Reading = noticed = checkedCard = warned = otherPage = Returning = false;
            Stage = Chapter.OnShelf;
            reaching = Interaction.None;
            Prompt = null;
            until = 0;
            shift.ResetShift();
            rules.ResetBay(false);
            Watchman.Reset();
            book.SetPositionAndRotation(bookHome, closed);
            book.gameObject.SetActive(true);
            spread.SetActive(false);
            readingRoom.ResetRoom();
            routes.ResetPuzzle();
            threadLight.enabled = true;
            sounds.Stop();
        }

        internal void ResumeStacks()
        {
            Stage=Chapter.Read;
            noticed=checkedCard=warned=otherPage=true;
            book.gameObject.SetActive(false);
            spread.SetActive(true);
            readingRoom.Read();
        }

        public void Open(DormitoryPass next)
        {
            next.theoBed.parent.gameObject.SetActive(false);
            next.waitingChair.SetActive(false);
            next.abandonedShoes.SetActive(false);
            next.paperBirds.gameObject.SetActive(false);
            aisle.SetActive(true);
            readingRoom.Enter();
        }

        void Say(string line, float seconds = 3.3f)
        {
            memory = line;
            until = Time.time + seconds;
        }

        public bool Inspect(Keyboard keys, TheoContact hands)
        {
            if (Inspecting) slip.UpdateReading(keys,false);
            if (routes.Inspect(keys,out bool unlocked))
            {
                if (unlocked)
                {
                    reaching = Interaction.Collect;
                    hands.StartReach(shelf.position);
                }
                return true;
            }
            if (!Reading) return false;
            if (keys != null && (keys.eKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame))
            {
                Reading = false;
                checkedCard = true;
                sounds.PlayOneShot(rustle,.43f);
                if (Stage == Chapter.OnShelf) Say("We kept our place with my red thread.");
            }
            return true;
        }

        public bool Watch(Vector3 pos, float crouch, float dt, TheoContact hands, Keyboard keys)
        {
            if (Returning)
            {
                if (Time.time-caughtAt < .86f) return false;
                Returning = false;
                Say("Break the light. Hide before he reaches me.");
            }
            readingRoom.Tick(pos, dt);
            if (Stage == Chapter.Read && readingRoom.PageTurned && !otherPage)
            {
                otherPage = true;
                Say("“Present.”", 2.3f);
            }
            if (!warned && pos.z > lamp.position.z-3.22f)
            {
                warned = true;
                Say("He always heard us on the bare boards.");
            }
            shift.Tick(pos,dt);
            if (!Watchman.Tick(pos,crouch,dt,hands.Busy,hands.Vaulting,keys)) return false;
            if (rules.Active) rules.RetryBay();
            if (shift.Active) shift.RetryRoom();
            sounds.PlayOneShot(catchSound,.44f);
            Watchman.Reset();
            Returning = true;
            caughtAt = Time.time;
            return true;
        }

        public bool Walk(Transform player, Keyboard keys, TheoContact hands, bool available)
        {
            Prompt = null;
            PromptPoint = null;
            Vector3 pos = player.position;
            if (!noticed && pos.z > desk.position.z-3.7f)
            {
                noticed = true;
                Say("“We’ll answer together.”",2.45f);
                sounds.PlayOneShot(rustle,.32f);
            }
            if (reaching != Interaction.None && !hands.Busy)
            {
                FinishReach();
                return true;
            }
            if (!available || hands.Busy || Returning)
            {
                if (Watchman.CanToss) Prompt = "F    Toss a marble";
                return false;
            }
            bool Near(Transform point) => Mathf.Abs(pos.z-point.position.z)<1.06f &&
                pos.x-point.position.x > -.12f && pos.x-point.position.x < 1.93f;
            Interaction action = Interaction.None;
            Transform target = null;
            if (Near(desk))
            {
                Prompt = checkedCard ? "E    Read again" : "E    Check the borrowing card";
                target = desk;
                action = Interaction.Card;
            }
            else if (Stage == Chapter.OnShelf && Near(shelf))
            {
                Prompt = routes.HasStrip ? "E    Turn the clasp" : "Locked. They left a strip on the reading table.";
                target = shelf;
                if (routes.HasStrip) action = Interaction.Lock;
            }
            else if (Stage == Chapter.Open && readingRoom.CanReply && Near(readingRoom.chairRail))
            {
                target = readingRoom.chairRail;
                action = Interaction.Reply;
                Prompt = "E    Knock back";
            }
            else if (Near(table))
            {
                target = table;
                if (Stage == Chapter.OnShelf)
                {
                    Prompt = routes.HasStrip ? "The clasp is back on the red book." : "E    Take the seating plan";
                    if (!routes.HasStrip) action = Interaction.Strip;
                }
                else if (Stage == Chapter.Carrying)
                {
                    Prompt = "E    Open The Nightingale";
                    action = Interaction.Place;
                }
                else if (Stage == Chapter.Open && readingRoom.NeedsChairHint)
                    Prompt = "The chair marked 023.";
                else if (Stage == Chapter.Answered && readingRoom.CanRead)
                {
                    Prompt = "E    Read the right page";
                    action = Interaction.Page;
                }
            }
            else if (Watchman.CanToss)
                Prompt = "C    Sneak       F    Toss a marble";
            else if (Mathf.Abs(pos.z-lamp.position.z)<2.38f && Stage!=Chapter.Read)
                Prompt = "C    Sneak";
            else if (!checkedCard && Mathf.Abs(pos.z-desk.position.z)<1.1f) Prompt = "A card under the lamp.";
            if (action == Interaction.None && Prompt == null && Memory == null)
            {
                if (Stage == Chapter.Read && readingRoom.CanLeave && pos.z >= table.position.z - 1)
                    Prompt = "Through the doors.";
                else if (Stage == Chapter.Open && readingRoom.NeedsChairHint && pos.z > table.position.z)
                    Prompt = "The chair marked 023.";
                else if (Stage == Chapter.Answered && readingRoom.CanRead && pos.z > table.position.z)
                    Prompt = "I still have my page.";
                else if (pos.z > end.position.z - 1.28f)
                {
                    if (Stage == Chapter.OnShelf) Prompt = routes.HasStrip ? "The clasp is back on the red book." : "Something on the reading table.";
                    if (Stage == Chapter.Carrying) Prompt = "The table is set for two.";
                }
            }
            if (action != Interaction.None) PromptPoint = target.position + Vector3.up*.18f;
            if (Watchman.CanToss && target!=null && Prompt!=null)
                Prompt += "       F    Toss a marble";
            if (action==Interaction.None || keys==null || !keys.eKey.wasPressedThisFrame) return false;
            if (action == Interaction.Lock)
            {
                routes.OpenLock();
                return true;
            }
            reaching=action;
            if (action == Interaction.Reply)
                hands.StartReach(target.position, readingRoom.Tap, stepBack: new Vector3(.43f,0,-.45f));
            else hands.StartReach(target.position);
            return true;
        }

        void FinishReach()
        {
            if (reaching != Interaction.Reply) sounds.PlayOneShot(rustle,.6f);
            switch(reaching)
            {
                case Interaction.Strip:
                    routes.TakeStrip();
                    break;
                case Interaction.Card:
                    Reading = true;
                    until = 0;
                    break;
                case Interaction.Collect:
                    Stage = Chapter.Carrying;
                    threadLight.enabled = false;
                    from = book.position;
                    movedAt = Time.time;
                    Say("You always saved me the right page.");
                    break;
                case Interaction.Place:
                    Stage = Chapter.Open;
                    book.gameObject.SetActive(false);
                    spread.SetActive(true);
                    readingRoom.OpenBook();
                    Say("“Once, a little bird sang for the emperor…”", 2.52f);
                    break;
                case Interaction.Reply:
                    Stage = Chapter.Answered;
                    readingRoom.Answer();
                    Say("“Your turn, Theo.”", 1.62f);
                    break;
                case Interaction.Page:
                    Stage = Chapter.Read;
                    readingRoom.Read();
                    Say("“…but it only sang when it was free.”",3.1f);
                    break;
            }
            reaching = Interaction.None;
        }

        void LateUpdate()
        {
            if (!aisle.activeSelf) return;
            if (Stage == Chapter.Carrying)
            {
                float t = Mathf.SmoothStep(0,1,(Time.time-movedAt)/.48f);
                Vector3 carry = chest.position + chest.rotation * new Vector3(.102f,-.061f,.115f);
                Vector3 target = reaching == Interaction.Place ? hand.position : carry;
                book.position = Vector3.Lerp(from,target,t) + Vector3.up * (.085f*Mathf.Sin(t*Mathf.PI));
                book.rotation = Quaternion.Slerp(closed,chest.rotation*Quaternion.Euler(83,12,-8),t);
            }
        }

        public bool ReachStacks(Transform player) => Stage == Chapter.Read && readingRoom.CanLeave &&
            player.position.z > end.position.z;
        public void DrawSlip(float width,float height)
        {
            if (Reading) slip.Draw(width,height,Stage == Chapter.Read);
            else routes.Draw(slip,width,height);
        }
        void OnDestroy()
        {
            Watchman?.Dispose();
            slip?.Dispose();
        }
    }
}
