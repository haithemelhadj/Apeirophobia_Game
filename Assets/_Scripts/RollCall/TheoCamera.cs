using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    public sealed class TheoCamera : MonoBehaviour
    {
        [Range(0.01f, 0.5f)] public float sensitivity = 0.105f;
        [Range(1f, 5f)] public float distance = 2.65f;
        [Range(35f, 75f)] public float fieldOfView = 46f;
        [Range(-0.6f, 0.6f)] public float shoulder = 0.23f;
        public LayerMask obstacles = 1;

        [Header("Side view")]
        [Range(6f, 13f)] public float trackDistance = 8.65f;
        [Range(23f, 42f)] public float trackLens = 31f;
        public bool SideView { get; private set; } = true;
        [Range(.35f, 1.5f)] public float sideZone = .94f;
        [Range(.35f, 1.6f)] public float depthZone = 1.05f;
        [Range(.12f, .6f)] public float settleTime = .29f;
        Vector2 anchor, rail, railVelocity;
        bool initialized;
        Camera view;
        float fogStart, fogEnd, clipDistance, extension;
        ClockworkLanding tower;
        float yaw, targetYaw, pitch, targetPitch, arm, returnSpeed;
        public float Yaw => SideView ? -90f : yaw;

        public void Initialize(Camera camera)
        {
            view = camera;
            fogStart = RenderSettings.fogStartDistance;
            fogEnd = RenderSettings.fogEndDistance;
            clipDistance = view.farClipPlane;
            if (TryGetComponent<RollCall>(out var chapter) && chapter.promise)
                tower = chapter.promise.landing;
        }

        internal void ReturnToSide()
        {
            SideView=true;
            Cursor.lockState=CursorLockMode.None;
        }

        public void ResetView()
        {
            CutToPlayer();
            yaw = targetYaw = 0f;
            targetPitch = pitch = 9f;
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

        // Slide the tracking point just enough to put Theo back on the edge.
        // It stays where he left it when he stops or reverses inside the zone.
        static float Track(float center, float position, float radius) =>
            Mathf.Clamp(center, position - radius, position + radius);

        // The repeated dormitory and stacks reuse world space. Rebase both
        // points together so the old camera velocity survives the doorway.
        internal void CrossSeam(float displacement)
        {
            anchor.y += displacement;
            rail.y += displacement;
        }

        internal void CutToPlayer()
        {
            SetExtension(0f);
            initialized = false;
            railVelocity = Vector2.zero;
            arm = distance;
            returnSpeed = 0;
        }

        static float Blend(float from, float to, float z) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, z));

        // Keep linear fog at the same distance from the set, even when
        // framing a tall room or running in a narrower window.
        internal float Extension => extension;
        internal void SetExtension(float extra)
        {
            if (Mathf.Approximately(extra, extension)) return;
            extension = extra;
            if (view) view.farClipPlane = clipDistance + extra;
            if (RenderSettings.fogMode != FogMode.Linear) return;
            RenderSettings.fogStartDistance = fogStart + extra;
            RenderSettings.fogEndDistance = fogEnd + extra;
        }

        void FollowSide(float dt)
        {
            var player = transform.position;
            var position = new Vector2(player.x, player.z);
            if (!initialized)
            {
                anchor = rail = position;
                initialized = true;
            }

            // X is depth into the room, Z is the horizontal axis of the shot.
            anchor.x = Track(anchor.x, position.x, depthZone);
            anchor.y = Track(anchor.y, position.y, sideZone);
            rail = Vector2.SmoothDamp(rail, anchor, ref railVelocity, settleTime, 4f, dt);

            if ((rail - anchor).sqrMagnitude < 0.000001f && railVelocity.sqrMagnitude < .0001f)
            {
                rail = anchor;
                railVelocity = Vector2.zero;
            }

            float z = rail.y;
            var aim = Quaternion.Euler(10.5f, -86f, 0);
            var focus = new Vector3(rail.x * .65f, 1.38f, z);
            float halfHeight = trackDistance * Mathf.Tan(trackLens * Mathf.Deg2Rad * .5f);
            float span = halfHeight;
            float aspect = 1.5f;

            // Pull back once on the approaches to the larger puzzle rooms.
            // No changes to the lens, angle or framing on button presses.
            float furnace = Blend(201, 208, z);
            float basin = Blend(221, 228, z);
            span = Mathf.Lerp(span, 2.72f, furnace);
            span = Mathf.Lerp(span, 3.43f, basin);
            focus.y += .42f * furnace + .78f * basin;

            // The two carriers and the bridge stay in one shot, including
            // during the brake test and the opening of the satchel.
            float shaft = Blend(243, 251, z);
            float landing = Blend(256.6f, 261.7f, z);
            var liftCenter = new Vector3(-.32f, 4.46f + landing * 1.5f, 254.76f + landing * 4.63f);
            focus = Vector3.Lerp(focus, liftCenter, shaft);
            span = Mathf.Lerp(span, 4.65f, shaft);

            // Keep both floors visible when climbing to the listening pipes.
            float wall = Blend(259.6f, 266.4f, z);
            float stair = Blend(270.2f, 277f, z);
            var wallCenter = new Vector3(-.62f, 8.64f, 269.49f + 4.76f * stair);
            focus = Vector3.Lerp(focus, wallCenter, wall);
            span = Mathf.Lerp(span, 3.96f, wall);

            if (tower && tower.gameObject.activeInHierarchy)
            {
                // One stationary wide shot holds all four floors and the dial.
                focus = tower.transform.position + new Vector3(-.7f, 5.55f, 0);
                span = 6.93f;
                aspect = 1.58f;
            }

            float boom = trackDistance * (span / halfHeight) * Mathf.Max(1f, aspect / view.aspect);
            SetExtension(Mathf.Max(0f, boom - (tower && tower.gameObject.activeInHierarchy ? 13f : trackDistance)));
            view.fieldOfView = trackLens;
            view.transform.SetPositionAndRotation(focus - aim * Vector3.forward * boom, aim);
        }

        public void Follow(TheoMotor motor, float dt)
        {
            if (dt <= 0f) return;
            if (SideView)
            {
                FollowSide(dt);
                return;
            }

            view.fieldOfView = fieldOfView;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 pivot = transform.position + Vector3.up * (.85f - .19f * motor.CrouchAmount);
            Vector3 desired = rotation * new Vector3(shoulder, 0, -distance);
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
            SetExtension(0f);
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
