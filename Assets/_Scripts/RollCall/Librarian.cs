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
        readonly Vector3 beamSize;
        readonly LanternKeeper keeper;
        readonly MaterialPropertyBlock haze = new MaterialPropertyBlock();
        static readonly int Tint = Shader.PropertyToID("_Tint");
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
            beamSize = room.beam.transform.localScale;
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
            Focus = destination = LastHeard = Floor(room.lamp.position);
            keeper.ResetRoute(Focus);
            if (impact.isActiveAndEnabled) impact.Stop();
            marble.gameObject.SetActive(false);
            room.search.transform.position = keeper.flame.position;
            room.beam.transform.localScale = beamSize;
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
            State = next;
            keeper.foley.React(next);
            age = 0;
        }

        void Footfall(TheoFoley.Contact step)
        {
            if (!enabled || step.sneaking || room.Inspecting || room.Returning) return;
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
                            outward = keeper.Position.z < room.lamp.position.z;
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
                        bool second = priority==2 && (++alarms%2==1);
                        priority = pause = 0;
                        if (second)
                        {
                            Vector3 desk = Floor(room.lamp.position)+new Vector3(-1.12f,0,1);
                            Vector3 stack = room.routes.coverShelf.transform.position;
                            check = (destination-desk).sqrMagnitude<(destination-stack).sqrMagnitude ? Floor(desk) : Floor(stack);
                            Change(Behaviour.DoublingBack);
                        }
                        else Change(Behaviour.Returning);
                    }
                    break;
                case Behaviour.DoublingBack:
                    if (age<1.28f)
                    {
                        goal = face = keeper.Route(keeper.Position.z<room.lamp.position.z+.47f);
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
            Vector3 ahead = keeper.Position + keeper.Forward*3.18f;
            // A sound never lets him shine the lantern backwards through his coat.
            var dir = face - keeper.Position;
            bool turning = Vector3.Dot(dir.normalized,keeper.Forward)<.48f;
            Focus = roaming || turning ? ahead : face;
            Vector3 source = keeper.flame.position;
            Vector3 aim = Focus + Vector3.up*.49f - source;
            // Once the bail reaches the target, tilt down instead of shining back
            // through his body and revealing somebody on the far side.
            float forward = Vector3.Dot(aim,keeper.Forward);
            if (forward < .24f)
            {
                aim += keeper.Forward*(.24f-forward);
                aim.y = Mathf.Min(-.34f,aim.y);
            }
            var search = room.search.transform;
            search.SetPositionAndRotation(source, Quaternion.LookRotation(aim));
            Transform beam = room.beam.transform;
            beam.rotation = Quaternion.FromToRotation(Vector3.down,search.forward);
        }

        bool Clear(Vector3 sample) => !Physics.Linecast(keeper.Position+Vector3.up*1.48f,
            sample,obstacles,QueryTriggerInteraction.Ignore);

        bool InLight(Vector3 sample)
        {
            var light = room.search;
            var eye = light.transform;
            var ray = sample-eye.position;
            if (ray.sqrMagnitude>light.range*light.range) return false;
            if (Vector3.Dot(Floor(sample)-keeper.Position,keeper.Forward)<-.08f) return false;
            // The hand leads the torso by a metre. Keep the near field continuous.
            Vector3 near = Floor(sample)-keeper.Position;
            if (near.sqrMagnitude<2.25f && Vector3.Dot(near.normalized,keeper.Forward)>.29f)
                return Clear(sample);
            float edge = Mathf.Cos(.5f*light.spotAngle*Mathf.Deg2Rad);
            return Vector3.Dot(ray.normalized,eye.forward)>edge &&
                !Physics.Linecast(eye.position,sample,obstacles,QueryTriggerInteraction.Ignore);
        }

        // Shorten the dust volume as the cone sweeps over a desk or shelf.
        // Changing its length must keep the top fixed to the lamp.
        void ClipDust()
        {
            Transform eye = room.search.transform;
            float length = beamSize.y;
            if (Physics.Raycast(eye.position,eye.forward,out var hit,length,obstacles,QueryTriggerInteraction.Ignore)
                && hit.point.y>.18f)
                length = Mathf.Min(length,hit.distance+.19f);
            room.beam.transform.position = eye.position+eye.forward*(length*.5f);
            room.beam.transform.localScale = beamSize*(length/beamSize.y);
        }

        void Illuminate()
        {
            float danger = Mathf.Max(Exposure,State==Behaviour.Suspicious ? .26f : 0);
            var warning = new Color(1,.235f,.062f);
            room.search.color = Color.Lerp(new Color(1,.81f,.52f),warning,danger);
            room.search.intensity = 6.4f+4.8f*danger;
            keeper.glow.color = Color.Lerp(new Color(1,.52f,.16f),warning,danger);
            haze.SetColor(Tint,Color.Lerp(new Color(1,.71f,.35f),warning,danger));
            room.beam.SetPropertyBlock(haze);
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
            if (room.Stage==LibraryThreshold.Chapter.Read)
            {
                if (enabled)
                {
                    Reset();
                    keeper.gameObject.SetActive(false);
                }
                room.search.intensity=0;
                room.beam.enabled=false;
                return false;
            }
            enabled = true;
            keeper.foley.Tick(pos,dt,State==Behaviour.Patrolling || State==Behaviour.Tending);
            room.beam.enabled = true;
            if (vault && !vaulting) Hear(pos,4,2);
            vaulting = vault;
            AdvanceMarble(dt);
            if (!thrown && cooldown<7.55f && marble.gameObject.activeSelf)
                marble.gameObject.SetActive(false);
            CanToss = State!=Behaviour.Chasing && State!=Behaviour.Seizing &&
                State!=Behaviour.Bracing && State!=Behaviour.Winded && !committed && cooldown<=0 && Mathf.Abs(pos.z-room.lamp.position.z)<3.4f;
            if (CanToss && keys!=null && keys.fKey.wasPressedThisFrame && !keys.eKey.wasPressedThisFrame)
            {
                Toss(pos);
                CanToss = false;
            }
            Sweep(dt);
            ClipDust();
            bool low = crouch>.52f;
            Vector3 sample = pos+Vector3.up*(low ? .54f : .82f);
            float distance = Vector3.Distance(Floor(pos),keeper.Position);
            bool reachable = !committed && distance<.94f && Clear(sample);
            bool seenBefore = Visible;
            Visible = !committed && (InLight(sample) || (distance<.69f && reachable));
            // A stationary Theo beyond the cart must not trigger endless bursts.
            unreachable = Visible && Vector3.Distance(keeper.Reachable(Floor(pos)),Floor(pos))>.94f ?
                unreachable+dt : 0;
            if (unreachable>1.65f && State!=Behaviour.Winded)
            {
                priority = pause = 0;
                outward = keeper.Position.z < room.lamp.position.z;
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
