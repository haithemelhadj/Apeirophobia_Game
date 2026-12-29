using UnityEngine;
using UnityEngine.InputSystem;
using Motion = Apeirophobia.RollCall.LanternKeeper.Motion;

namespace Apeirophobia.RollCall
{
    // A single Keeper changes beats out of view. Furniture and the lending
    // puzzle persist independently from his current search or pursuit.
    public sealed class NightShift : MonoBehaviour
    {
        public CopyRoom copy;
        public CounterweightRoom desks;
        public LanternKeeper keeper;
        public Transform book, cradle, key, ring, lockPlate, grille, file;
        public BoxCollider[] bins;
        public Renderer[] nearStacks;
        public Light deskLight, vaultLight;
        public AudioSource sound;
        public AudioClip knock, paper, latch, roll;

        public enum Beat { Away, Windows, Archive }
        public enum Loan { Shelved, Carrying, Misplaced, Borrowed, Opened, Returned }
        public Beat Area { get; private set; }
        public Loan Stage { get; private set; }
        public bool Active => Area!=Beat.Away;
        public bool Windows => Area==Beat.Windows;
        public bool Engrossed => Windows ? echo : Stage>=Loan.Misplaced && Stage<Loan.Returned && !suspicious;
        public bool Finished => Stage==Loan.Returned && filed;
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public string Thought => memory>0 ? line : null;
        public Vector3 Origin => Floor(Windows ? copy.panes[1].transform.position :
            cradle.position+Vector3.forward*2.6f);
        public Vector3 Retry => Windows ? Origin+new Vector3(.88f,.02f,-5.12f) :
            Stage<Loan.Misplaced ? new Vector3(-.78f,.02f,home.z-.45f) :
            Origin+new Vector3(.95f,.02f,-3.24f);

        Vector3 home, bottom;
        Quaternion binding;
        Transform hand;
        float age, memory, opening, grace, absence;
        bool echo, sorting, filed, opened, suspicious;
        string line;
        static Vector3 Floor(Vector3 v) => new Vector3(0,0,v.z);

        public void Initialize(Transform grip)
        {
            hand = grip;
            home = book.position;
            binding = book.rotation;
            bottom = grille.position;
        }

        public void View(bool side)
        {
            foreach(var stack in nearStacks) stack.forceRenderingOff = side;
        }

        void Say(string text,float seconds=4)
        {
            line = text;
            memory = seconds;
        }

        public void ResetShift()
        {
            Area = Beat.Away;
            Stage = Loan.Shelved;
            Prompt = null;
            Point = null;
            age = memory = opening = grace = absence = 0;
            echo = sorting = filed = opened = suspicious = false;
            book.SetPositionAndRotation(home,binding);
            key.gameObject.SetActive(false);
            grille.position = bottom;
            deskLight.intensity = .8f;
            vaultLight.intensity = .18f;
            sound.Stop();
        }

        public void RetryRoom()
        {
            age = grace = absence = 0;
            sorting = suspicious = false;
            Prompt = null;
            Point = null;
            if (Windows)
            {
                echo = copy.Stage==CopyRoom.Passage.Clear;
                copy.RetryEcho();
                Say("The windows remember my loud steps.");
            }
            else
            {
                if (Stage==Loan.Borrowed) Stage = Loan.Misplaced;
                if (Stage>=Loan.Misplaced) grace = 8;
                Say(Stage==Loan.Opened ? "I still owe him the key." : "Wait until he bends over the book.");
            }
        }

        public void Tick(Vector3 pos,float dt)
        {
            memory -= dt;
            if (copy.Stage!=CopyRoom.Passage.Closed && pos.z>copy.leftDoor.position.z-1 &&
                pos.z<copy.shutter.position.z+5.4f && !Active && !opened)
            {
                Area = Beat.Windows;
                Say("My footsteps came back from the glass.");
            }
            if (Windows)
            {
                if (copy.Stage==CopyRoom.Passage.Clear && pos.z>copy.shutter.position.z+5.4f)
                {
                    opened = true;
                    Area = Beat.Away;
                    memory = 0;
                }
                return;
            }
            if (desks.Stage!=CounterweightRoom.Passage.Through) return;
            if (Area==Beat.Away && pos.z>home.z-1.4f && !Finished)
            {
                Area = Beat.Archive;
                age = 0;
                Say("He put every book back himself.");
            }
            if (Area!=Beat.Archive) return;
            grace = Mathf.Max(0,grace-dt);
            if (Stage>=Loan.Opened)
            {
                opening = Mathf.Min(1,opening+dt*.56f);
                grille.position = bottom+Vector3.up*(3.78f*Mathf.SmoothStep(0,1,opening));
                vaultLight.intensity = .18f+1.4f*opening;
            }
            if (Stage==Loan.Borrowed || Stage==Loan.Opened)
            {
                absence += dt;
                if (!suspicious && absence>22)
                {
                    suspicious = true;
                    sorting = false;
                    Say("He’s checking his belt. I need the book again.");
                    sound.PlayOneShot(latch,.47f);
                }
            }
            if (Finished && pos.z>bottom.z+1.9f)
            {
                Area = Beat.Away;
                key.gameObject.SetActive(false);
            }
        }

        public void Follow()
        {
            if (Area!=Beat.Archive) return;
            if (Stage==Loan.Carrying)
                book.SetPositionAndRotation(hand.position,hand.rotation);
            bool borrowed = Stage==Loan.Borrowed || Stage==Loan.Opened;
            key.gameObject.SetActive(true);
            key.SetPositionAndRotation(borrowed ? hand.position : ring.position+Vector3.down*.17f,
                Quaternion.Euler(0,0,borrowed ? 0 : 76));
        }

        public void Echo()
        {
            if (!Windows || echo) return;
            echo = true;
            age = 0;
            Say("Stay low, away from the glass.");
        }

        public bool Guide(float dt,ref Vector3 goal,ref Vector3 face,ref float pace,ref Motion pose)
        {
            if (Windows)
            {
                face = echo ? copy.panes[0].transform.position : copy.panes[2].transform.position;
                goal = keeper.Reachable(face);
                pace = echo ? 1.14f : .72f;
                if (Vector3.Distance(goal,keeper.Position)<.16f)
                {
                    pace = 0;
                    pose = echo ? Motion.Inspect : Motion.Listen;
                    if (echo && copy.Stage==CopyRoom.Passage.Clear && age<1.6f)
                    {
                        float before = age;
                        age += dt;
                        if ((before<.52f && age>=.52f)||(before<1.21f && age>=1.21f))
                            sound.PlayOneShot(knock,.31f);
                    }
                }
                return true;
            }
            if (Stage<Loan.Misplaced || Stage==Loan.Returned || suspicious) return false;
            face = new Vector3(cradle.position.x,0,cradle.position.z);
            goal = keeper.Reachable(face);
            pace = .91f;
            if (Vector3.Distance(keeper.Position,goal)<.15f)
            {
                pace = 0;
                age += dt;
                pose = age%5<2.65f ? Motion.Shelve : Motion.Inspect;
                sorting = age>.68f;
            }
            else sorting = false;
            return true;
        }

        public void Interrupt()
        {
            sorting = false;
            age = 0;
        }

        // He faces the shelves to sort. Only the foreground side is safe,
        // and approaching upright before he bends still gives Theo away.
        public bool BehindKeeper(Vector3 pos,bool low) =>
            Area==Beat.Archive && pos.x>.48f && (sorting || grace>0 || (low && Engrossed));

        bool Offer(Vector3 target,string action,bool available,Keyboard keys,TheoContact hands,System.Action contact,bool careful=false)
        {
            Point = target;
            Prompt = available ? "E    "+action : "Stand to interact";
            if (!available || keys==null || !keys.eKey.wasPressedThisFrame) return false;
            hands.StartReach(target,contact,careful:careful);
            return true;
        }

        public bool Interact(Vector3 pos,Keyboard keys,TheoContact hands,bool available)
        {
            Prompt = null;
            Point = null;
            if (Area!=Beat.Archive || hands.Busy) return false;
            bool Near(Vector3 v) => Mathf.Abs(pos.z-v.z)<.89f && Mathf.Abs(pos.x-v.x)<1.27f;
            if (Stage==Loan.Shelved && Near(home))
                return Offer(home,"Take the book",available,keys,hands,()=>{
                    Stage = Loan.Carrying;
                    sound.PlayOneShot(paper,.43f);
                    Say("Leave it on the returns stand beyond the cart.");
                });
            foreach(var bin in bins)
            {
                Vector3 d = pos-bin.transform.position;
                if (Mathf.Abs(d.x)>.69f || Mathf.Abs(d.z)>1.23f || Mathf.Abs(d.z)<.49f) continue;
                Point = bin.bounds.center+Vector3.up*.27f;
                Prompt = available ? "Space    Climb the book cart" : "Stand to climb";
                if (!available || keys==null || !keys.spaceKey.wasPressedThisFrame) return false;
                hands.Vault(bin,-Mathf.Sign(d.z));
                return true;
            }
            if (Near(cradle.position) && (Stage==Loan.Carrying || suspicious))
                return Offer(cradle.position,"Misplace the book",available,keys,hands,()=>{
                    book.SetPositionAndRotation(cradle.position,binding);
                    if (Stage==Loan.Carrying) Stage = Loan.Misplaced;
                    age = absence = 0;
                    suspicious = false;
                    sound.PlayOneShot(paper,.58f);
                    Say("Duck away from the shelves. Wait for him to bend.");
                });
            bool borrowed = Stage==Loan.Borrowed || Stage==Loan.Opened;
            if (!suspicious && sorting && Mathf.Abs(pos.z-keeper.Position.z)<1.12f && pos.x>.48f)
            {
                Vector3 at = keeper.Position+new Vector3(.44f,.77f,.27f);
                return Offer(at,borrowed ? "Slip the key back" : "Lift the archive key",available,keys,hands,()=>{
                    if (!sorting) return;
                    sound.PlayOneShot(latch,.34f);
                    if (!borrowed)
                    {
                        Stage = Loan.Borrowed;
                        absence = 0;
                        Say("The lock is past the last lamp. Bring the key back.");
                    }
                    else
                    {
                        Stage = Stage==Loan.Opened ? Loan.Returned : Loan.Misplaced;
                        grace = 2.2f;
                        if (Stage==Loan.Returned)
                        {
                            sorting = false;
                            Say(filed ? "He never noticed." : "Our records are inside.");
                        }
                    }
                },careful:true);
            }
            if (Near(lockPlate.position) && Stage<Loan.Opened)
            {
                if (Stage==Loan.Borrowed)
                    return Offer(lockPlate.position,"Unlock the archive",available,keys,hands,()=>{
                        Stage = Loan.Opened;
                        sound.PlayOneShot(roll,.43f);
                        Say("The key. I have to put it back.");
                    });
                Prompt = "Locked. He carries the key.";
            }
            if (Stage>=Loan.Opened && Near(file.position) && !filed)
                return Offer(file.position,"Read the register",available,keys,hands,()=>{
                    filed = true;
                    sound.PlayOneShot(paper,.41f);
                    Say("021 and 023. Both signatures look like mine.",7);
                });
            if (pos.z>bottom.z+.5f && !Finished)
                Prompt = !filed ? "The open register." : "Return the key to his belt.";
            return false;
        }
    }
}
