using UnityEngine;

namespace Apeirophobia.RollCall
{
    [RequireComponent(typeof(CharacterController), typeof(TheoGait))]
    public sealed class TheoMotor : MonoBehaviour
    {
        [Header("Ground movement (metres and seconds)")]
        [Min(0.1f)] public float walkSpeed = 1.06f;
        [Min(0.1f)] public float runSpeed = 2.36f;
        [Min(1f)] public float acceleration = 8.8f;
        [Min(1f)] public float braking = 13.8f;
        [Min(90f)] public float turnRate = 730f;

        [Tooltip("Seconds to build pressure on the first step.")]
        [Range(.01f, .16f)] public float pushOff = .085f;
        [Tooltip("Seconds to reach maximum turn rate.")]
        [Range(.02f, .16f)] public float turnIn = .075f;

        [Header("Crouch")]
        [Range(.65f, 1f)] public float crouchHeight = .88f;
        [Range(.2f, 1f)] public float sneakSpeed = .6f;
        public float CrouchAmount { get; private set; }
        float standingHeight, posture;
        Vector3 standingCenter;
        readonly Collider[] clearance = new Collider[12];
        CharacterController capsule;
        TheoGait gait;
        Transform body;
        Vector3 momentum;
        float facing, yawVelocity, drive;

        public Vector3 Velocity { get; private set; }
        public float RunAmount => Mathf.InverseLerp(walkSpeed, runSpeed, Velocity.magnitude);

        public void Initialize(Animator model)
        {
            capsule = GetComponent<CharacterController>();
            standingHeight = capsule.height;
            standingCenter = capsule.center;
            body = model.transform;
            gait = GetComponent<TheoGait>();
            gait.Initialize(model);
        }

        public void ResetPose()
        {
            momentum = Velocity = Vector3.zero;
            facing = yawVelocity = drive = 0f;
            body.rotation = Quaternion.identity;
            posture = CrouchAmount = 0;
            capsule.height = standingHeight;
            capsule.center = standingCenter;
            gait.ResetPose();
        }

        // Authored contact paths own facing and displacement until control returns.
        public void FollowContact(Vector3 target, float heading, float dt, bool approach)
        {
            if (dt <= 0) return;
            momentum = Vector3.zero;
            yawVelocity = drive = 0f;
            facing = heading;
            body.rotation = Quaternion.Euler(0, heading, 0);
            Vector3 from = transform.position;
            capsule.Move(target - from);
            Vector3 travel = transform.position - from;
            travel.y = 0;
            Velocity = travel / dt;
            gait.Step(approach ? travel.magnitude : 0, walkSpeed, runSpeed, 0, 0, dt);
        }

        bool BlockedAbove()
        {
            float radius = capsule.radius - capsule.skinWidth;
            Vector3 top = transform.position + standingCenter + Vector3.up * (standingHeight * .5f - radius);
            Vector3 from = top - Vector3.up * (standingHeight - capsule.height);
            int count = Physics.OverlapCapsuleNonAlloc(from, top, radius, clearance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == clearance.Length) return true;
            for (int i = 0; i < count; i++)
                if (clearance[i] != capsule && !Physics.GetIgnoreLayerCollision(gameObject.layer, clearance[i].gameObject.layer))
                    return true;
            return false;
        }

        void SetPosture(bool held, float dt)
        {
            if (!held && posture > 0 && BlockedAbove()) held = true;
            float next = Mathf.MoveTowards(posture, held ? 1 : 0, dt / (held ? .26f : .32f));
            if (next == posture) return;
            posture = next;
            CrouchAmount = Mathf.SmoothStep(0, 1, posture);
            float low = Mathf.Clamp(crouchHeight, 2 * capsule.radius, standingHeight);
            float height = Mathf.Lerp(standingHeight, low, CrouchAmount * CrouchAmount);
            capsule.height = height;
            capsule.center = standingCenter - Vector3.up * ((standingHeight - height) * .5f);
        }

        public void Step(Vector2 input, bool run, float cameraYaw, float dt, bool crouch = false)
        {
            if (dt <= 0) return;
            SetPosture(crouch && gait.CanCrouch, dt);
            Vector3 wish = Quaternion.Euler(0, cameraYaw, 0) *
                Vector3.ClampMagnitude(new Vector3(input.x, 0, input.y), 1f);
            bool steering = wish.sqrMagnitude > .0001f;
            float targetYaw = steering ? Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg : facing;
            float oldFacing = facing;
            float angle = Mathf.DeltaAngle(facing, targetYaw);
            float pace = Mathf.Lerp(walkSpeed, sneakSpeed, CrouchAmount);
            float speed = run && posture == 0 ? runSpeed : pace;

            // Integrate the short push and pivot in small steps. Move the capsule once.
            int count = Mathf.Clamp(Mathf.CeilToInt(dt * 120f), 1, 40);
            float h = dt / count;
            Vector3 displacement = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                float error = Mathf.DeltaAngle(facing, targetYaw);
                float maxYaw = turnRate * Mathf.Lerp(1f, .83f, Mathf.Clamp01(momentum.magnitude / runSpeed));
                float desiredYaw = Mathf.Clamp(error * 24f, -maxYaw, maxYaw);
                yawVelocity = Mathf.MoveTowards(yawVelocity, desiredYaw, maxYaw * h / turnIn);
                // Settle on the requested heading without oscillating past it.
                if (!steering || Mathf.Abs(error) < .15f || yawVelocity * error < 0f)
                    yawVelocity = 0f;
                facing += Mathf.Abs(error) < .15f ? error : Mathf.Clamp(yawVelocity * h, -Mathf.Abs(error), Mathf.Abs(error));

                float alignment = Mathf.Clamp01(Mathf.Cos(Mathf.DeltaAngle(facing, targetYaw) * Mathf.Deg2Rad));
                Vector3 target = wish * (speed * alignment);
                bool brake = Vector3.Dot(momentum, target) < momentum.sqrMagnitude;
                drive = Mathf.MoveTowards(drive, steering && alignment > .08f && !brake ? 1f : 0f, h / pushOff);
                float force = acceleration * Mathf.Lerp(.43f, 1.12f, Mathf.SmoothStep(0, 1, drive));
                // A strong catch followed by a softer last step, even after a short tap.
                float drag = braking * Mathf.Lerp(.57f, 1.32f, Mathf.Clamp01(momentum.magnitude / runSpeed));
                Vector3 next = Vector3.MoveTowards(momentum, target, (brake ? drag : force) * h);
                displacement += (momentum + next) * (.5f * h);
                momentum = next;
            }

            float angularSpeed = (facing - oldFacing) / dt;
            facing = Mathf.DeltaAngle(0f, facing);
            body.rotation = Quaternion.Euler(0f, facing, 0f);
            Vector3 start = transform.position;
            capsule.Move(displacement + Vector3.down * (2f * dt));
            Vector3 travel = transform.position - start;
            travel.y = 0;
            Velocity = travel / dt;

            // Discard blocked momentum. Use the displacement before the room wraps.
            if ((capsule.collisionFlags & CollisionFlags.Sides) != 0)
            {
                momentum = Vector3.ClampMagnitude(Velocity, momentum.magnitude);
                if (momentum.sqrMagnitude < 0.0025f) momentum = Vector3.zero;
            }

            gait.Step(travel.magnitude, pace, runSpeed, angle, angularSpeed, dt, CrouchAmount);
        }
    }
}