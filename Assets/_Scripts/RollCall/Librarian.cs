using UnityEngine;
using UnityEngine.InputSystem;
using Motion = Apeirophobia.RollCall.LanternKeeper.Motion;

namespace Apeirophobia.RollCall
{
    // Sound supplies a position once. Only clear sight refreshes a pursuit.
    public sealed class Librarian
    {
        public enum Behaviour { Patrolling, Suspicious, Investigating, Searching, Returning, Chasing, Seizing,
            Tending, Bracing, Winded, DoublingBack }
        public Behaviour State { get; private set; }
        public Vector3 LastHeard { get; private set; }
        public Vector3 Focus { get; private set; }
        public float Exposure { get; private set; }
        public bool Visible { get; private set; }
        public bool CanToss { get; private set; }

        readonly LibraryThreshold room;
        readonly TheoGait gait;
        readonly Transform hand;
        readonly Transform marble;
        readonly AudioSource impact;
        readonly int obstacles;
        readonly LanternKeeper keeper;
        KeeperRules Rules => room.rules;
        NightShift Later => room.shift;
        bool Away => Rules.Active || Later.Active;
        bool Occupied => Rules.Active ? Rules.Occupied : Later.Active && Later.Engrossed;
        Vector3 Origin => Later.Active ? Later.Origin : Rules.Active ? Rules.Origin : Floor(room.lamp.position);
        Vector3 destination, velocity, lead, check, sweepAxis;
        Vector3 Shelf => Floor(room.lamp.position)+new Vector3(.77f,0,.19f);
        bool counting, shelve;
        int alarms;
        float unreachable, pause, lost, age, linger, cooldown, flight, priority;
        bool outward, thrown, bounced, vaulting, enabled;
        const float Radius = .046f;
        const float Gravity = 12f;

        public Librarian(LibraryThreshold library, TheoGait pose, Transform throwingHand)
        {
            room = library;
            gait = pose;
            hand = throwingHand;
            marble = room.marble.transform;
            impact = room.marble;
            keeper = room.keeper;
            obstacles = Physics.DefaultRaycastLayers & ~(1 << gait.gameObject.layer);
            gait.Foley.Planted += Footfall;
        }

        public void Dispose()
        {
            if (gait && gait.Foley) gait.Foley.Planted -= Footfall;
        }

        public void Reset()
        {
            enabled = Visible = vaulting = thrown = bounced = CanToss = false;
            outward = true;
            lead = Vector3.zero;
            counting = shelve = false;
            alarms = 0;
            unreachable = Exposure = lost = pause = priority = age = cooldown = flight = 0;
            State = Behaviour.Patrolling;
            Focus = destination = LastHeard = Origin;
            keeper.ResetRoute(Focus,Rules.Active,Later.Active ? Later : null);
            if (impact.isActiveAndEnabled) impact.Stop();
            marble.gameObject.SetActive(false);
            Illuminate();
        }

        static Vector3 Floor(Vector3 p) => new Vector3(p.x,0,p.z);

        void Change(Behaviour next)
        {
            if (next==Behaviour.Searching)
            {
                sweepAxis = destination-keeper.Position;
                if (sweepAxis.sqrMagnitude<.085f) sweepAxis = keeper.Forward*1.7f;
            }
            if (Rules.Active && (next==Behaviour.Suspicious || next==Behaviour.Seizing))
                Rules.Interrupt();
            if (Later.Active && (next==Behaviour.Suspicious || next==Behaviour.Seizing))
                Later.Interrupt();
            State = next;
            keeper.foley.React(next);
            age = 0;
        }

        void Footfall(TheoFoley.Contact step)
        {
            if (!enabled || step.sneaking || room.Inspecting || room.Returning) return;
            if (Occupied && !step.running && State==Behaviour.Patrolling) return;
            Vector3 pos = gait.transform.position;
            float reach = step.running ? 5.4f : 2.25f;
            if (Mathf.Abs(pos.x)<.85f) reach *= .77f;
            Hear(pos,reach,step.running ? 2 : 1);
        }

        void Hear(Vector3 point, float reach, int strength)
        {
            Vector3 source = Floor(point);
            if ((source-keeper.Position).sqrMagnitude > reach*reach) return;
            if (State==Behaviour.Chasing || State==Behaviour.Seizing || State==Behaviour.Bracing || State==Behaviour.Winded || Visible || (priority>strength && State!=Behaviour.Returning)) return;
            LastHeard = source;
            destination = source;
            priority = strength;
            linger = strength==3 ? 9.35f : strength==2 ? 2.3f : 1.4f;
            // A series of steps can move the destination without restarting the hesitation.
            if (State==Behaviour.Patrolling || State==Behaviour.Returning ||
                State==Behaviour.Tending || State==Behaviour.DoublingBack)
            {
                pause = 0;
                Change(Behaviour.Suspicious);
            }
            else if (State==Behaviour.Searching) Change(Behaviour.Investigating);
        }

        void Sweep(float dt)
        {
            age += dt;
            var route = keeper.Route(outward);
            Vector3 goal = keeper.Position;
            Vector3 face = destination;
            float pace = 0;
            var pose = Motion.Listen;
            switch (State)
            {
                case Behaviour.Patrolling:
                case Behaviour.Returning:
                    if (Away)
                    {
                        if (State==Behaviour.Returning) Change(Behaviour.Patrolling);
                        if (Later.Active)
                        {
                            if (Later.Guide(dt,ref goal,ref face,ref pace,ref pose)) break;
                        }
                        else if (Rules.Guide(keeper,dt,ref goal,ref face,ref pace,ref pose)) break;
                        goal = face = route;
                        pace = .72f;
                        if (Vector3.Distance(goal,keeper.Position)<.065f) outward = !outward;
                        break;
                    }
                    // On the way back, stop to put a volume in order.
                    bool shelf = shelve && !outward && State==Behaviour.Patrolling;
                    goal = face = shelf ? Shelf : route;
                    pace = .79f;
                    if (Vector3.Distance(goal,keeper.Position)<.055f)
                    {
                        if (State==Behaviour.Returning)
                        {
                            shelve = false;
                            Change(Behaviour.Patrolling);
                        }
                        if (shelf || outward)
                        {
                            counting = outward;
                            shelve = false;
                            Change(Behaviour.Tending);
                        }
                        else
                        {
                            if (pause<=0) pause = 1.25f;
                            pause -= dt;
                            face = keeper.Position+Vector3.right;
                            if (pause<=0) outward = true;
                        }
                    }
                    break;
                case Behaviour.Tending:
                    face = counting ? Floor(room.table.position) : Shelf+Vector3.right;
                    if (age>(counting ? .46f : .82f))
                        pose = counting ? Motion.Attendance : Motion.Shelve;
                    if (age>(counting ? 4.08f : 3.7f))
                    {
                        outward = false;
                        shelve = counting;
                        Change(Behaviour.Patrolling);
                    }
                    break;
                case Behaviour.Suspicious:
                    pose = Motion.Hush;
                    if (age>.64f) Change(Behaviour.Investigating);
                    break;
                case Behaviour.Bracing:
                    pose = Motion.Brace;
                    if (age>.42f) Change(Behaviour.Chasing);
                    break;
                case Behaviour.Chasing:
                    // Lead a moving child briefly. 'lead' freezes on loss of sight.
                    goal = keeper.Reachable(destination+lead);
                    pace = 3.14f;
                    if (lost>.54f || age>1.27f)
                    {
                        pace = 0;
                        pose = Motion.Spent;
                        Change(Behaviour.Winded);
                    }
                    break;
                case Behaviour.Winded:
                    pose = Motion.Spent;
                    if (age>1.85f)
                    {
                        if (Vector3.Distance(destination,keeper.Reachable(destination))>.94f)
                        {
                            priority = pause = 0;
                            outward = keeper.Position.z < Origin.z;
                            Change(Behaviour.Returning);
                            break;
                        }
                        priority = 2;
                        linger = 2.55f;
                        Change(Behaviour.Investigating);
                    }
                    break;
                case Behaviour.Investigating:
                    goal = keeper.Reachable(destination);
                    pace = 1.08f;
                    if (Vector3.Distance(goal,keeper.Position)<.07f) Change(Behaviour.Searching);
                    break;
                case Behaviour.Searching:
                    pose = Motion.Inspect;
                    // Sweep about a fixed heading even if standing on the sound source.
                    float arc = 18*Mathf.Sin(age*1.62f);
                    face = keeper.Position+Quaternion.AngleAxis(arc,Vector3.up)*sweepAxis;
                    if (age>linger)
                    {
                        // Every other serious lead earns a second look. The marble
                        // always buys a full, predictable crossing.
                        bool second = !Later.Active && priority==2 && (++alarms%2==1);
                        priority = pause = 0;
                        if (second)
                        {
                            Vector3 desk = Rules.Active ? Rules.Cover : Origin+new Vector3(-1.12f,0,1);
                            Vector3 stack = Rules.Active ? Rules.bell.position : room.routes.coverShelf.transform.position;
                            check = (destination-desk).sqrMagnitude<(destination-stack).sqrMagnitude ? Floor(desk) : Floor(stack);
                            Change(Behaviour.DoublingBack);
                        }
                        else Change(Behaviour.Returning);
                    }
                    break;
                case Behaviour.DoublingBack:
                    if (age<1.28f)
                    {
                        goal = face = keeper.Route(keeper.Position.z<Origin.z+.47f);
                        pace = .83f;
                    }
                    else
                    {
                        face = check;
                        goal = keeper.Reachable(check);
                        pace = age<1.93f ? 0 : .88f;
                        pose = age<1.93f ? Motion.Hush : Motion.Inspect;
                        if (age>4.65f) Change(Behaviour.Returning);
                    }
                    break;
                case Behaviour.Seizing:
                    pose = Motion.Seize;
                    break;
            }
            keeper.Move(goal,face,pace,dt,pose);
            bool roaming = State==Behaviour.Patrolling || State==Behaviour.Returning;
            Focus = roaming ? keeper.Position+keeper.Forward : face;
        }

        bool Clear(Vector3 sample) => !Physics.Linecast(keeper.Position+Vector3.up*1.48f,
            sample,obstacles,QueryTriggerInteraction.Ignore);

        // The glass is the centre of the pool. Sample the same radius as the
        // point light, with solid furniture between the flame and Theo as cover.
        bool InLight(Vector3 sample)
        {
            Vector3 source = keeper.flame.position;
            float radius = keeper.glow.range;
            return (sample-source).sqrMagnitude < radius*radius &&
                !Physics.Linecast(source,sample,obstacles,QueryTriggerInteraction.Ignore);
        }

        void Illuminate()
        {
            float danger = Mathf.Max(Exposure,State==Behaviour.Suspicious ? .26f : 0);
            keeper.glow.color = Color.Lerp(new Color(1,.54f,.19f),new Color(1,.20f,.058f),danger);
        }

        void Toss(Vector3 pos)
        {
            cooldown = 9.2f;
            flight = 0;
            thrown = true;
            bounced = false;
            marble.position = hand.position;
            marble.gameObject.SetActive(true);
            // Aim across the runner. Low shelves and desk edges can intercept the arc.
            float side = pos.x > .85f ? -1 : 1;
            var landing = Floor(room.lamp.position)+new Vector3(side>0 ? 1.61f : -1.39f,Radius,.18f);
            float time = Mathf.Clamp(Vector3.Distance(pos,landing)*.37f,.69f,1.28f);
            velocity = (landing-marble.position)/time + Vector3.up*(.5f*Gravity*time);
            gait.Foley.Cloth(.24f);
        }

        void AdvanceMarble(float dt)
        {
            cooldown = Mathf.Max(0,cooldown-dt);
            if (!thrown) return;
            // Probe each short segment even on slow frames. Only the first impact draws attention.
            while (dt>0 && flight<2.25f)
            {
                float h = Mathf.Min(dt,.025f);
                dt -= h;
                flight += h;
                Vector3 step = velocity*h - Vector3.up*(.5f*Gravity*h*h);
                velocity.y -= Gravity*h;
                if (!Physics.SphereCast(marble.position,Radius,step.normalized,out var hit,step.magnitude,
                    obstacles,QueryTriggerInteraction.Ignore))
                {
                    marble.position += step;
                    continue;
                }
                marble.position = hit.point + hit.normal*(Radius+.003f);
                impact.pitch = bounced ? 1.24f : 1.08f;
                impact.PlayOneShot(room.routes.tick,bounced ? .23f : .56f);
                if (bounced)
                {
                    thrown = false;
                    return;
                }
                Hear(hit.point,6f,3);
                bounced = true;
                velocity = Vector3.Reflect(velocity,hit.normal)*.29f;
            }
            if (flight>=2.25f) thrown = false;
        }

        public bool Tick(Vector3 pos,float crouch,float dt,bool committed,bool vault,Keyboard keys)
        {
            if (room.Stage==LibraryThreshold.Chapter.Read && !Away)
            {
                if (enabled)
                {
                    Reset();
                    keeper.gameObject.SetActive(false);
                }
                return false;
            }
            if (Away && !keeper.InGallery) Reset();
            enabled = true;
            keeper.foley.Tick(pos,dt,State==Behaviour.Patrolling || State==Behaviour.Tending);
            if (Rules.Active) Rules.Tick(dt);
            if (vault && !vaulting) Hear(pos,4,2);
            vaulting = vault;
            AdvanceMarble(dt);
            if (!thrown && cooldown<7.55f && marble.gameObject.activeSelf)
                marble.gameObject.SetActive(false);
            CanToss = !Away && State!=Behaviour.Chasing && State!=Behaviour.Seizing &&
                State!=Behaviour.Bracing && State!=Behaviour.Winded && !committed && cooldown<=0 && Mathf.Abs(pos.z-room.lamp.position.z)<3.4f;
            if (CanToss && keys!=null && keys.fKey.wasPressedThisFrame && !keys.eKey.wasPressedThisFrame)
            {
                Toss(pos);
                CanToss = false;
            }
            Sweep(dt);
            bool low = crouch>.52f;
            Vector3 sample = pos+Vector3.up*(low ? .54f : .82f);
            float distance = Vector3.Distance(Floor(pos),keeper.Position);
            bool reachable = !committed && distance<.94f && Clear(sample);
            bool seenBefore = Visible;
            // When his hands are full, a low silhouette in the outer spill can
            // slip past. Standing up or brushing his sleeve still gives Theo away.
            bool distracted = Occupied && low && State==Behaviour.Patrolling;
            bool noticed = !distracted || (sample-keeper.flame.position).sqrMagnitude<.78f;
            Visible = !committed && !Later.BehindKeeper(pos,low) && ((noticed && InLight(sample)) || (distance<.69f && reachable));
            // A stationary Theo beyond the cart must not trigger endless bursts.
            unreachable = Visible && Vector3.Distance(keeper.Reachable(Floor(pos)),Floor(pos))>.94f ?
                unreachable+dt : 0;
            if (unreachable>1.65f && State!=Behaviour.Winded)
            {
                priority = pause = 0;
                outward = keeper.Position.z < Origin.z;
                Change(State==Behaviour.Chasing ? Behaviour.Winded : Behaviour.Returning);
                unreachable = 0;
            }
            if (State==Behaviour.Returning && age<.81f && distance>1.25f) Visible = false;
            if (State==Behaviour.Winded)
            {
                unreachable = 0;
                Exposure = Mathf.MoveTowards(Exposure,0,dt*1.55f);
                Illuminate();
                return false;
            }
            if (State==Behaviour.Seizing)
            {
                if (age>=.46f)
                {
                    if (reachable && distance<.92f) return true;
                    Change(Behaviour.Winded);
                }
            }
            else if (Visible)
            {
                lost = 0;
                Vector3 travel = Floor(pos)-destination;
                Vector3 estimate = Vector3.ClampMagnitude(travel*(.29f/Mathf.Max(dt,.001f)),.58f);
                lead = seenBefore && distance>1.48f ? Vector3.Lerp(lead,estimate,1-Mathf.Exp(-dt*8)) : Vector3.zero;
                destination = Floor(pos);
                linger = 2.4f;
                priority = 2;
                Exposure = Mathf.MoveTowards(Exposure,1,dt*(low ? .69f : 1.36f));
                if (reachable && (distance<.58f || Exposure>=.78f))
                {
                    Exposure = 1;
                    Change(Behaviour.Seizing);
                }
                else if (Exposure>=.78f && State!=Behaviour.Chasing && State!=Behaviour.Bracing)
                    Change(Behaviour.Bracing);
                else if (State==Behaviour.Patrolling || State==Behaviour.Returning ||
                         State==Behaviour.Tending || State==Behaviour.DoublingBack)
                    Change(Behaviour.Suspicious);
                else if (State==Behaviour.Searching && Vector3.Distance(Focus,destination)>.54f)
                    Change(Behaviour.Investigating);
            }
            else
            {
                lost += dt;
                if (State==Behaviour.Bracing && lost>.27f) Change(Behaviour.Investigating);
                if (State!=Behaviour.Chasing) Exposure = Mathf.MoveTowards(Exposure,0,dt*1.48f);
            }
            Illuminate();
            return false;
        }
    }
}
