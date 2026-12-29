using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The lamp has a last heard position, never a live reference to a hidden player.
    public sealed class Librarian
    {
        public enum Behaviour { Patrolling, Suspicious, Investigating, Searching, Returning }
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
        readonly Vector3 beamSize, beamHome;
        readonly MaterialPropertyBlock haze = new MaterialPropertyBlock();
        static readonly int Tint = Shader.PropertyToID("_Tint");
        Vector3 destination, velocity;
        float phase, age, linger, cooldown, flight, priority;
        bool thrown, bounced, vaulting, enabled;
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
            beamHome = room.beam.transform.localPosition;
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
            Exposure = phase = priority = age = cooldown = flight = 0;
            State = Behaviour.Patrolling;
            Focus = destination = LastHeard = Floor(room.lamp.position);
            room.lamp.localRotation = Quaternion.identity;
            if (impact.isActiveAndEnabled) impact.Stop();
            marble.gameObject.SetActive(false);
            room.beam.transform.localPosition = beamHome;
            room.beam.transform.localScale = beamSize;
            Illuminate();
        }

        static Vector3 Floor(Vector3 p) => new Vector3(p.x,0,p.z);

        void Change(Behaviour next)
        {
            State = next;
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
            if ((source-Floor(room.lamp.position)).sqrMagnitude > reach*reach) return;
            if (Visible || (priority>strength && State!=Behaviour.Returning)) return;
            LastHeard = source;
            destination = source;
            priority = strength;
            linger = strength==3 ? 5.35f : strength==2 ? 2.3f : 1.4f;
            // A series of steps can move the destination without restarting the hesitation.
            if (State==Behaviour.Patrolling || State==Behaviour.Returning) Change(Behaviour.Suspicious);
            else if (State==Behaviour.Searching) Change(Behaviour.Investigating);
        }

        void Sweep(float dt)
        {
            age += dt;
            var origin = Floor(room.lamp.position);
            Vector3 patrol = origin + new Vector3(3.25f*Mathf.Sin(phase),0,.86f*Mathf.Cos(phase));
            switch(State)
            {
                case Behaviour.Patrolling:
                    phase += dt*.77f;
                    Focus = patrol;
                    break;
                case Behaviour.Suspicious:
                    if (age > .26f) Change(Behaviour.Investigating);
                    break;
                case Behaviour.Investigating:
                    Focus = Vector3.MoveTowards(Focus,destination,dt*5.6f);
                    if (Vector3.Distance(Focus,destination)<.06f) Change(Behaviour.Searching);
                    break;
                case Behaviour.Searching:
                    float radius = Mathf.SmoothStep(0,priority==3 ? .32f : .48f,age/.76f);
                    Focus = destination + radius * new Vector3(Mathf.Sin(age*3.2f),0,.71f*Mathf.Cos(age*2.5f));
                    if (age > linger)
                    {
                        priority = 0;
                        Change(Behaviour.Returning);
                    }
                    break;
                case Behaviour.Returning:
                    Focus = Vector3.MoveTowards(Focus,patrol,dt*2.24f);
                    if (Vector3.Distance(Focus,patrol)<.04f) Change(Behaviour.Patrolling);
                    break;
            }
            room.lamp.rotation = Quaternion.FromToRotation(Vector3.down, Focus-room.lamp.position);
        }

        bool InLight(Vector3 sample)
        {
            var light = room.search;
            var eye = light.transform;
            var ray = sample-eye.position;
            if (ray.sqrMagnitude>light.range*light.range) return false;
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
            room.beam.transform.localPosition = beamHome + Vector3.up*((beamSize.y-length)*.5f);
            room.beam.transform.localScale = beamSize*(length/beamSize.y);
        }

        void Illuminate()
        {
            float danger = Mathf.Max(Exposure,State==Behaviour.Suspicious ? .26f : 0);
            var warning = new Color(1,.13f,.045f);
            room.search.color = Color.Lerp(new Color(1,.81f,.52f),warning,danger);
            room.search.intensity = 19+13*danger;
            haze.SetColor(Tint,Color.Lerp(new Color(1,.71f,.35f),warning,danger));
            room.beam.SetPropertyBlock(haze);
        }

        void Toss(Vector3 pos)
        {
            cooldown = 7.2f;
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
                if (enabled) Reset();
                room.search.intensity=0;
                room.beam.enabled=false;
                return false;
            }
            enabled = true;
            room.beam.enabled = true;
            if (vault && !vaulting) Hear(pos,4,2);
            vaulting = vault;
            AdvanceMarble(dt);
            if (!thrown && cooldown<5.55f && marble.gameObject.activeSelf)
                marble.gameObject.SetActive(false);
            CanToss = !committed && cooldown<=0 && Mathf.Abs(pos.z-room.lamp.position.z)<3.4f;
            if (CanToss && keys!=null && keys.fKey.wasPressedThisFrame && !keys.eKey.wasPressedThisFrame)
            {
                Toss(pos);
                CanToss = false;
            }
            Sweep(dt);
            ClipDust();
            bool low = crouch>.52f;
            Visible = !committed && InLight(pos+Vector3.up*(low ? .54f : .82f));
            if (Visible)
            {
                // Vision overrides sound, but the lamp can only track a visible child.
                destination = Floor(pos);
                linger = 2.4f;
                priority = 2;
                if (State==Behaviour.Patrolling || State==Behaviour.Returning)
                    Change(Behaviour.Suspicious);
                if (State==Behaviour.Searching && Vector3.Distance(Focus,destination)>.54f)
                    Change(Behaviour.Investigating);
            }
            float speed = Visible ? (low ? .66f : 1.32f) : 1.72f;
            Exposure = Mathf.MoveTowards(Exposure,Visible ? 1 : 0,speed*dt);
            Illuminate();
            return Exposure>=1;
        }
    }
}
