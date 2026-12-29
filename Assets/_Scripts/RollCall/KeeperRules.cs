using UnityEngine;
using UnityEngine.InputSystem;
using Motion = Apeirophobia.RollCall.LanternKeeper.Motion;

namespace Apeirophobia.RollCall
{
    // The second visit to the gallery. The props are physical state, separate
    // from the Keeper's attention, so he can abandon a job and return to it.
    public sealed class KeeperRules : MonoBehaviour
    {
        public Transform ladder, cord, bell, drawer, chair, brake;
        public Light lamp, catchLight;
        public Renderer wick;
        public AudioSource effects;
        public AudioClip chime, runner, scrape, click;
        public bool Active { get; private set; }
        public bool Dark { get; private set; }
        public bool Released { get; private set; }
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public string Thought => messageTime>0 ? message : null;

        public enum Job { None, Fetch, Roll, Relight, Return, Desk, Drawer, Chair }
        public Job Duty { get; private set; }
        public bool Occupied => Duty!=Job.None;
        public bool Free => Dark && slide>.96f && Duty==Job.Desk;
        public Vector3 Origin => new Vector3(0,0,lamp.transform.position.z);
        // Restart at the same arch the corridor fold brought Theo through.
        public Vector3 RetryAt(Transform arch) => new Vector3(Released ? 0 : cord.position.x,.02f,arch.position.z);
        public Vector3 Cover => new Vector3(0,0,chair.position.z);

        Vector3 park, shut, tucked, hanging;
        float brightness, slide, open, pulled, ring, tug, timer, messageTime;
        int calls, repeats;
        bool drawerOpen, chairOut, summoned, servicing, away;
        string message;

        public void Initialize()
        {
            park = ladder.position;
            shut = drawer.position;
            tucked = chair.position;
            hanging = cord.position;
            brightness = lamp.intensity;
        }

        public void ResetBay(bool enter)
        {
            Active = enter;
            gameObject.SetActive(enter);
            Dark = Released = drawerOpen = chairOut = summoned = false;
            slide = open = pulled = ring = tug = 0;
            calls = repeats = 0;
            Prompt = null;
            Point = null;
            messageTime = 0;
            Work(Job.None);
            if (enter)
            {
                // Show him correcting the chair before the player needs his habits.
                chairOut = true;
                pulled = 1;
                Work(Job.Chair);
                Say("He never left a chair out.",3.5f);
            }
            if (effects.isPlaying) effects.Stop();
            SetProps();
        }

        public void RetryBay()
        {
            if (!Released)
            {
                // Recreate the chair distraction and the full service window.
                ResetBay(true);
                lamp.intensity = brightness;
                wick.enabled = true;
                Say("The lamp, then the service bell.",4);
                return;
            }

            Prompt = null;
            Point = null;
            Work(Job.None);
            summoned = false;
            Say("The brake is loose. Listen.",4);
        }

        public void Retire()
        {
            Work(Job.None);
            Active = false;
            Prompt = null;
            Point = null;
            messageTime = 0;
            catchLight.enabled = false;
        }

        public void Say(string line,float duration=3.35f)
        {
            message = line;
            messageTime = duration;
        }

        void Sound(AudioClip clip,float level)
        {
            effects.PlayOneShot(clip,level);
        }

        void SetProps()
        {
            ladder.position = Vector3.Lerp(park,new Vector3(park.x,park.y,Origin.z),slide);
            drawer.position = shut+Vector3.right*(.25f*open);
            chair.position = tucked-Vector3.right*(.32f*pulled);
            bell.localRotation = Quaternion.Euler(20*ring*Mathf.Sin(23*ring),0,0);
            cord.position = hanging-Vector3.up*(.105f*tug);
            brake.localRotation = Quaternion.Euler(Released ? 67 : Free ? 20 : 0,0,0);
            catchLight.enabled = Free && !Released;
        }

        public void Tick(float dt)
        {
            messageTime -= dt;
            ring = Mathf.Max(0,ring-dt*.88f);
            tug = Mathf.Max(0,tug-dt*2);
            open = Mathf.MoveTowards(open,drawerOpen ? 1 : 0,dt*2.7f);
            pulled = Mathf.MoveTowards(pulled,chairOut ? 1 : 0,dt*1.74f);
            lamp.intensity = Mathf.MoveTowards(lamp.intensity,Dark ? 0 : brightness,dt*8);
            wick.enabled = !Dark;
            SetProps();
        }

        // Reach starts from the aisle side. Only the hand-contact event mutates a prop.
        public bool Interact(Vector3 pos,Keyboard keys,TheoContact hands,bool standing)
        {
            Prompt = null;
            Point = null;
            if (!Active || Released || hands.Busy) return false;
            bool Near(Transform t) => Mathf.Abs(pos.z-t.position.z)<.84f &&
                Mathf.Abs(pos.x-t.position.x)<1.23f;
            Transform item;
            string verb;
            if (Near(bell) && !summoned && Duty!=Job.Desk) { item=bell; verb="Ring for service"; }
            else if (Near(cord) && !Dark) { item=cord; verb="Put out the lamp"; }
            else if (Near(drawer) && !drawerOpen) { item=drawer; verb="Open a drawer"; }
            else if (Near(chair) && !chairOut) { item=chair; verb="Pull out the chair"; }
            else if (Near(brake))
            {
                item=brake;
                verb="Release the shelf brake";
                if (!Free)
                {
                    Point = brake.position;
                    Prompt = Dark ? "The bell could call him away." : "The ladder covers the brake.";
                    return false;
                }
            }
            else
            {
                if (pos.z>park.z+.55f && !Free) Prompt="The shelf brake is behind the ladder.";
                else if (summoned) Prompt="Wait for him to leave the ladder.";
                else if (Dark && !summoned && Duty!=Job.Desk) Prompt="Ring the bell before he lights it.";
                else if (Free) Prompt="The brake is free. Stay low.";
                return false;
            }
            Vector3 target = item.position;
            target.y = .68f;
            target.x = Mathf.Clamp(target.x,-1.12f,1.12f);
            Point = target;
            Prompt = standing ? "E    "+verb : "Stand to interact";
            if (!standing || keys==null || !keys.eKey.wasPressedThisFrame) return false;
            hands.StartReach(target,()=>Touch(item),approachSide:target.x<0 ? 1 : -1);
            return true;
        }

        void Touch(Transform item)
        {
            if (!Active || Released) return;
            if (item==brake)
            {
                if (!Free) { Say("He took hold of it again."); return; }
                Released = true;
                Sound(click,.72f);
                Say("Wait for the other step. Then look back.",5.2f);
                return;
            }
            if (item==cord)
            {
                Dark = true;
                tug = 1;
                Sound(click,.46f);
                Say("He’ll need the ladder. The bell’s back by the arch.",4.25f);
                if (Duty==Job.Desk) summoned = true;
                Work(Job.Fetch);
            }
            if (item==bell)
            {
                if (ring>.1f || Duty==Job.Desk || summoned) return;
                ring = 1;
                Sound(chime,.48f);
                summoned = true;
                if (!Dark && slide<.01f) Say("He always answered. Even after closing.");
                else Say("When he lets go, I can reach the brake.",4);
            }
            if (item==drawer || item==chair)
            {
                if (item==drawer) drawerOpen = true;
                else chairOut = true;
                Say(item==chair ? "He always pushed it back." : "He hated an open drawer.",2.2f);
                Sound(item==chair ? scrape : click,.43f);
            }
        }

        void Work(Job job)
        {
            Duty = job;
            servicing = away = false;
            timer = 0;
        }

        public void Interrupt()
        {
            if (Duty==Job.Desk && Dark) summoned = true;
            Work(Job.None);
        }

        public bool Guide(LanternKeeper keeper,float dt,ref Vector3 goal,ref Vector3 face,
            ref float pace,ref Motion pose)
        {
            if (Duty==Job.None)
            {
                if (Dark && slide<.99f) Work(slide==0 ? Job.Fetch : Job.Roll);
                else if (summoned) Work(Job.Desk);
                else if (Dark) Work(Job.Relight);
                else if (slide>0) Work(Job.Return);
                else if (drawerOpen) Work(Job.Drawer);
                else if (chairOut) Work(Job.Chair);
                else return false;
            }
            // Finish rolling to the next stop before letting go of the ladder.
            if (summoned && Duty!=Job.Fetch && Duty!=Job.Roll && Duty!=Job.Return && Duty!=Job.Desk)
                Work(Job.Desk);
            if (Duty==Job.Desk && summoned)
            {
                calls++;
                summoned = false;
                if (Dark) Sound(click,.55f);
            }
            var item = Duty==Job.Desk ? bell : Duty==Job.Drawer ? drawer :
                Duty==Job.Chair ? chair : Duty==Job.Relight ? cord : ladder;
            face = new Vector3(item.position.x,0,item.position.z);
            goal = keeper.Reachable(face);
            pace = Duty==Job.Desk ? 1.05f : .83f;
            if (Duty==Job.Roll || Duty==Job.Return)
            {
                bool rolling = Duty==Job.Roll;
                if (Mathf.Abs(keeper.Position.z-face.z)<.32f)
                {
                    if (!away) { Sound(runner,.29f); away = true; }
                    slide = Mathf.MoveTowards(slide,rolling ? 1 : 0,dt*.29f);
                }
                goal = keeper.Reachable(new Vector3(face.x,0,Mathf.MoveTowards(face.z,rolling ? Origin.z : park.z,.19f)));
                if (slide==(rolling ? 1 : 0))
                    Work(rolling ? (summoned ? Job.Desk : Job.Relight) : Job.None);
                return true;
            }
            if (Vector3.Distance(goal,keeper.Position)>.12f && !servicing) return true;
            servicing = true;
            pace = 0;
            timer += dt;
            pose = Duty==Job.Desk ? Motion.Attendance : Duty==Job.Relight ? Motion.Hush : Motion.Shelve;
            if (Duty==Job.Fetch && timer>.81f) Work(Job.Roll);
            else if (Duty==Job.Desk)
            {
                // Allow the crouched crossing and reach on repeat calls, too.
                float inspection = Dark && !Released
                    ? Mathf.Max(18f,21f-(calls-1)*1.55f)
                    : Mathf.Max(10.25f,13.6f-(calls-1)*1.55f);
                if (timer>inspection)
                {
                    if (Dark && !Released) Say("He’s going back to the lamp.");
                    Work(Job.None);
                }
            }
            else if (Duty==Job.Relight && timer>6.25f)
            {
                Dark = false;
                Sound(click,.42f);
                Work(Job.Return);
            }
            else if ((Duty==Job.Drawer || Duty==Job.Chair) && timer>Mathf.Max(1.25f,(Duty==Job.Chair ? 5.85f : 3.3f)-repeats*.65f))
            {
                if (Duty==Job.Drawer) drawerOpen = false;
                else chairOut = false;
                Sound(Duty==Job.Drawer ? click : scrape,.34f);
                repeats++;
                Work(Job.None);
            }
            return true;
        }
    }
}
