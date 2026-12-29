using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    public sealed class TheoCamera : MonoBehaviour
    {
        [Range(0.01f, 0.5f)] public float sensitivity = 0.105f;
        [Range(1f, 5f)] public float distance = 2.65f;
        [Range(35f, 75f)] public float fieldOfView = 46f;
        [Range(0f, 8f)] public float runWidening = 4f;
        [Range(-0.6f, 0.6f)] public float shoulder = 0.23f;
        public LayerMask obstacles = 1;

        [Header("Side view")]
        [Range(6f, 13f)] public float trackDistance = 8.65f;
        [Range(23f, 42f)] public float trackLens = 31f;
        public bool SideView { get; private set; } = true;
        float lead, depth;
        Camera view;
        EmptyLift lift;
        ClockworkLanding tower;
        float yaw, targetYaw, pitch, targetPitch, run, arm, returnSpeed;
        Vector3 followOffset;
        public float Yaw => SideView ? -90f : yaw;

        public void Initialize(Camera camera)
        {
            view = camera;
            if (TryGetComponent<RollCall>(out var chapter) && chapter.promise)
            {
                lift=chapter.promise.lift;
                tower=chapter.promise.landing;
            }
        }

        internal void ReturnToSide()
        {
            SideView=true;
            Cursor.lockState=CursorLockMode.None;
        }

        public void ResetView()
        {
            lead = 0.8f;
            depth = 0;
            yaw = targetYaw = run = returnSpeed = 0f;
            targetPitch = pitch = 9f;
            arm = distance;
            followOffset = Vector3.zero;
        }

        public void ReadOrbit(float dt)
        {
            if (Keyboard.current?.tabKey.wasPressedThisFrame == true)
            {
                SideView = !SideView;
                Cursor.lockState = CursorLockMode.None;
                ResetView();
            }
            if (SideView) return;
            Mouse mouse = Mouse.current;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Cursor.lockState = CursorLockMode.None;
            if (mouse != null && Application.isFocused)
            {
                if (mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
                else if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 delta = mouse.delta.ReadValue() * sensitivity;
                    targetYaw += delta.x;
                    targetPitch = Mathf.Clamp(targetPitch - delta.y, -22f, 55f);
                }
            }
            float response = 1f - Mathf.Exp(-38f * dt);
            yaw = Mathf.Lerp(yaw, targetYaw, response);
            pitch = Mathf.Lerp(pitch, targetPitch, response);
        }

        public void Follow(TheoMotor motor, float dt, float listen, float absence, float answer, float pursuit, float wait)
        {
            if (dt <= 0f) return;
            run = Mathf.Lerp(run, motor.RunAmount, 1f - Mathf.Exp(-4.8f * dt));
            if (SideView)
            {
                if(tower && tower.gameObject.activeInHierarchy)
                {
                    // Keep the dial and the route in frame on stairs. Ease in to
                    // see the footsteps reaching the threshold while bracing.
                    var origin=tower.transform.position;
                    float zoom=tower.CloseUp;
                    float height=transform.position.y-origin.y;
                    Vector3 center=origin+new Vector3(-.7f,5.14f+.374f*height,0);
                    center=Vector3.Lerp(center,new Vector3(0,transform.position.y+1.16f,transform.position.z*.62f+origin.z*.38f),zoom);
                    var aimClock=Quaternion.Euler(7.7f+zoom*10,-90,0);
                    view.fieldOfView=44;
                    float boom=Mathf.Lerp(15.57f,8.18f,zoom)*Mathf.Max(1,1.58f/view.aspect);
                    view.transform.SetPositionAndRotation(center-aimClock*Vector3.forward*boom,aimClock);
                    return;
                }
                // All smoothing is relative to Theo. Crossing a room boundary never pans backwards.
                float travel = motor.Velocity.z;
                float target = Mathf.Abs(travel) < 0.08f ? Mathf.Lerp(.58f, -1.12f, listen) :
                    Mathf.Sign(travel) * Mathf.Lerp(1.03f, 1.57f, run);
                if (motor.Velocity.sqrMagnitude < .01f)
                    target = Mathf.Lerp(Mathf.Lerp(target, 1.49f, absence), .12f, answer);
                lead = Mathf.Lerp(lead, target, 1f - Mathf.Exp(-3.4f * dt));
                depth = Mathf.Lerp(depth, transform.position.x * 0.55f, 1f - Mathf.Exp(-4f * dt));
                float furnace = Mathf.SmoothStep(0,1,Mathf.InverseLerp(203,208,transform.position.z))
                    * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(213,217,transform.position.z)));
                float basin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(224,228,transform.position.z));
                float lens = trackLens + basin*10.2f + furnace * 3.6f + run * 1.6f - answer * 11.5f - wait * 6.5f + pursuit * 2.8f;
                view.fieldOfView = lens;
                float framing = Mathf.Max(1f, 1.5f / view.aspect);
                Vector3 focus = new Vector3(depth, 1.38f + basin*(.914f+.256f*transform.position.y) + furnace*.42f - wait*.37f - .075f * motor.CrouchAmount - .54f * answer, transform.position.z + basin*Mathf.Lerp(3.14f,.08f,Mathf.InverseLerp(228,234,transform.position.z)) + lead - wait * .7f + pursuit*.48f);
                // Reveal both carriers together so the player can read the brake timing.
                float shaft=Mathf.SmoothStep(0,1,Mathf.InverseLerp(246.4f,251.7f,transform.position.z));
                float landing=Mathf.SmoothStep(0,1,Mathf.InverseLerp(256.8f,261.1f,transform.position.z));
                focus.y=Mathf.Lerp(focus.y,4.457f+landing*1.5f,shaft);
                focus.z=Mathf.Lerp(focus.z,254.76f+lead*.17f+landing*4.63f,shaft);
                view.fieldOfView=Mathf.Lerp(lens,55.8f-landing*13,shaft);
                if(lift && lift.SatchelFocus>0)
                {
                    // Give the two folded birds a moment of their own before the ascent.
                    float amount=lift.SatchelFocus;
                    focus=Vector3.Lerp(focus,lift.bag.position+new Vector3(.19f,.72f,-.14f),amount);
                    view.fieldOfView=Mathf.Lerp(view.fieldOfView,26.4f,amount);
                }
                // Show the speaking tube and its outlet in one frame. Pan to the stairwell at the far end.
                float wall=Mathf.SmoothStep(0,1,Mathf.InverseLerp(260.9f,265.7f,transform.position.z));
                float upper=Mathf.InverseLerp(6,9.1f,transform.position.y);
                float along=transform.position.z;
                var listening=new Vector3(-.62f,8.627f+upper*1.117f,
                    Mathf.Lerp(269.49f,274.25f,Mathf.InverseLerp(270.8f,276.98f,along))+lead*.22f);
                focus=Vector3.Lerp(focus,listening,wall);
                view.fieldOfView=Mathf.Lerp(view.fieldOfView,46.8f-6.87f*upper,wall);
                Quaternion angle = Quaternion.Euler(10.5f+pursuit*4f, -86f+pursuit*34f+wait*31f, 0f);
                view.transform.SetPositionAndRotation(focus - angle * Vector3.forward * (trackDistance * framing), angle);
                return;
            }
            view.fieldOfView = fieldOfView + run * runWidening;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            // Filter a relative offset so a room wrap never sends the camera across the map.
            followOffset = Vector3.Lerp(followOffset, -motor.Velocity * 0.072f, 1f - Mathf.Exp(-9f * dt));
            Vector3 pivot = transform.position + Vector3.up * (.85f - .19f * motor.CrouchAmount);
            Vector3 desired = rotation * new Vector3(shoulder, 0, -distance) + followOffset;
            // Check the line of sight as well as the boom. Bed end panels extend above
            // the mattress collider, so keep the lens on Theo's side of the furniture.
            float limit = desired.magnitude;
            Vector3 direction = desired / limit;
            if (Physics.SphereCast(pivot, 0.16f, direction, out RaycastHit hit, limit, obstacles, QueryTriggerInteraction.Ignore))
                limit = Mathf.Max(0.04f, hit.distance - 0.045f);
            Vector3 flat = Vector3.ProjectOnPlane(desired, Vector3.up);
            if (Physics.SphereCast(pivot, 0.18f, flat.normalized, out RaycastHit rail, flat.magnitude,
                    obstacles, QueryTriggerInteraction.Ignore))
                limit = Mathf.Min(limit, Mathf.Max(0.04f, rail.distance - 0.04f) * desired.magnitude / flat.magnitude);

            // Retract immediately to stay outside geometry, ease back once clear.
            if (limit < arm)
            {
                arm = limit;
                returnSpeed = 0;
            }
            else arm = Mathf.SmoothDamp(arm, limit, ref returnSpeed, 0.16f, 8f, dt);
            // When backed against a wall, keep Theo below the sightline without hiding him.
            Vector3 offset = direction * arm;
            float close = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.08f, 2.15f, arm));
            float rise = close * Mathf.Max(0, 1.78f - offset.y);
            if (rise > 0f && Physics.SphereCast(pivot + offset, 0.15f, Vector3.up, out RaycastHit overhead,
                    rise, obstacles, QueryTriggerInteraction.Ignore))
                rise = Mathf.Max(0, overhead.distance - 0.02f);
            offset.y += rise;
            float horizontal = new Vector2(offset.x, offset.z).magnitude;
            float elevation = Mathf.Atan2(offset.y, horizontal + close * 0.205f) * Mathf.Rad2Deg;
            float aim = Mathf.Lerp(pitch, elevation, Mathf.Clamp01(close * 2f));
            view.transform.SetPositionAndRotation(pivot + offset, Quaternion.Euler(aim, yaw, 0f));
        }

        void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
