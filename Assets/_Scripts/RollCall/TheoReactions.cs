using UnityEngine;

namespace Apeirophobia.RollCall
{
    // Upper-body reactions run on top of whichever stride or posture the player chose.
    internal sealed class TheoReactions
    {
        readonly Transform body, chest, neck, head;
        Vector3 soundDirection;
        float listenTime, glanceTime, fearTime, cooldown, yaw, strength, shoulder;
        public float FearTime => fearTime;
        public float Blink => Mathf.Max(Pulse(listenTime, .035f, .08f, .17f) * strength,
                                       Pulse(fearTime, .06f, .12f, .22f));

        public TheoReactions(Animator model)
        {
            body = model.transform;
            chest = model.GetBoneTransform(HumanBodyBones.Chest);
            neck = model.GetBoneTransform(HumanBodyBones.Neck);
            head = model.GetBoneTransform(HumanBodyBones.Head);
            Reset();
        }

        public void Reset()
        {
            listenTime = glanceTime = fearTime = 10f;
            yaw = cooldown = strength = 0f;
        }

        public void Hesitate()
        {
            if (fearTime >= 1.6f) fearTime = 0;
        }

        public void CheckShoulder(float side)
        {
            if (glanceTime < 1.3f) return;
            glanceTime = 0;
            shoulder = Mathf.Sign(side);
            listenTime = 10f;
        }

        public void Hear(Vector3 origin, float radius, float intensity, bool scripted)
        {
            if ((!scripted && cooldown > 0) || glanceTime < 1.3f || radius <= 0 || intensity <= 0) return;
            Vector3 delta = origin - body.position;
            delta.y = 0;
            float distance = delta.magnitude;
            if (distance >= radius) return;
            // Keep the bearing across the dormitory wrap, where world positions jump.
            soundDirection = distance > .01f ? delta / distance : body.forward;
            strength = Mathf.Clamp01(intensity * Mathf.Lerp(1f, .42f, distance / radius));
            listenTime = 0;
            cooldown = 4.5f;
        }

        static float Pulse(float t, float rise, float hold, float end)
        {
            return Mathf.SmoothStep(0, 1, t / rise) *
                   (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hold, end, t)));
        }

        public void Step(float dt)
        {
            fearTime += dt;
            glanceTime += dt;
            listenTime += dt;
            cooldown = Mathf.Max(0, cooldown - dt);
        }

        public void Apply(float turn, float strideOrCrouch, float dt)
        {
            float flinch = strength * Pulse(listenTime, .085f, .115f, .42f);
            float listen = Pulse(listenTime - .055f, .19f, .62f, 1.22f);
            float glance = Pulse(glanceTime, .24f, .76f, 1.32f);
            float attention = Mathf.Max(listen, glance);
            float bearing = Vector3.SignedAngle(body.forward, soundDirection, Vector3.up);
            // Keep the same shoulder when the source passes directly behind the player.
            if (Mathf.Abs(bearing) > 155f && Mathf.Abs(yaw) > 40f)
                bearing = Mathf.Sign(yaw) * Mathf.Abs(bearing);
            float target = glance > 0 ? shoulder * 118f : Mathf.Clamp(bearing, -111f, 111f);
            float desired = target * attention * (1 - Mathf.Clamp01(Mathf.Abs(turn) / 38f)) * (1 - .11f * strideOrCrouch);
            yaw = Mathf.Lerp(yaw, desired, 1 - Mathf.Exp(-22f * dt));
            float tuck = 14f * flinch + 17f * strideOrCrouch * Pulse(fearTime, .13f, .23f, .68f);
            if (Mathf.Abs(yaw) < .01f && tuck < .01f && attention == 0) return;
            // Share the turn, accounting for the existing idle glance and steering pose.
            float current = Vector3.SignedAngle(body.forward, Vector3.ProjectOnPlane(head.forward, Vector3.up), Vector3.up);
            float twist = Mathf.Clamp(yaw - Mathf.Clamp(current, -35, 35) * attention, -120, 120);
            chest.Rotate(Vector3.up, twist * .34f, Space.World);
            chest.localRotation *= Quaternion.Euler(tuck * .55f, 0, -3f * flinch - tuck * .25f);
            if (neck) neck.Rotate(Vector3.up, twist * .24f, Space.World);
            head.Rotate(Vector3.up, twist * (neck ? .42f : .66f), Space.World);
            head.localRotation *= Quaternion.Euler(tuck * .45f - 6f * listen - 4f * glance, 0,
                -Mathf.Sign(twist) * (7f * listen + 3f * glance));
        }
    }
}