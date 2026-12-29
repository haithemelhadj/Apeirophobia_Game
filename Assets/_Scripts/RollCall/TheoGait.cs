using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Apeirophobia.RollCall
{
    // A single gait clock keeps the lead foot consistent when switching speeds.
    public sealed class TheoGait : MonoBehaviour
    {
        public AnimationClip idle;
        public AnimationClip walk;
        public AnimationClip sprint;
        public AnimationClip crouch, sneak, hesitate;
        [Min(.1f)] public float sneakStride = .54f;
        public bool CanCrouch => crouch && sneak;
        TheoReactions reactions;
        public TheoFoley Foley { get; private set; }
        AnimationClipPlayable lowIdle, creeping, startled;
        float lowTime, lowWeight;

        public void BrushScarf() => wake += Vector3.forward*.74f-Vector3.right*.42f;
        public void Hesitate() => reactions.Hesitate();
        public void CheckShoulder(float side) => reactions.CheckShoulder(side);
        public void HearSound(Vector3 position, float radius, float intensity = 1f, bool scripted = false)
            => reactions.Hear(position, radius, intensity, scripted);

        [Tooltip("Metres per full left/right cycle, measured on Theo's retargeted rig.")]
        [Min(0.1f)] public float walkStride = 0.742f;
        [Min(0.1f)] public float runStride = 1.18f;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable action;
        AnimationClip actionClip;
        float actionWeight, fold;

        public void SampleAction(AnimationClip clip, float seconds, float weight, float knees = 0f)
        {
            if (clip != actionClip)
            {
                if (action.IsValid())
                {
                    graph.Disconnect(mixer, 6);
                    graph.DestroyPlayable(action);
                }
                action = AddClip(clip, 6);
                actionClip = clip;
            }
            action.SetTime(seconds);
            actionWeight = Mathf.Clamp01(weight);
            fold = knees * actionWeight;
        }
        AnimationClipPlayable standing, walking, running;
        Transform chest, head, body;
        public Renderer scarf;
        public SkinnedMeshRenderer face;
        int blinkIndex = -1;
        public Transform focus;
        [Range(0, 1)] public float hemMotion = .9f;
        SkinnedMeshRenderer coat;
        int billow, brake, sweepLeft, sweepRight, kneeFold;
        Vector3 bindOffset;
        float previousSpeed, blinkTime, catchWeight, pitchVelocity;
        Vector3 hem, hemVelocity;
        float attention, trail;
        Vector3 wake;
        MaterialPropertyBlock cloth;
        static readonly int Right = Shader.PropertyToID("_Right");
        static readonly int Anchor = Shader.PropertyToID("_Anchor");
        static readonly int Wind = Shader.PropertyToID("_Wind");
        float phase, idleTime, movement, runningWeight, gaze, bank, pitch;

        public void Initialize(Animator animator)
        {
            Foley = TheoFoley.Attach(transform);
            cloth = new MaterialPropertyBlock();
            body = animator.transform;
            bindOffset = body.localPosition;
            reactions = new TheoReactions(animator);
            if (face && face.sharedMesh)
                blinkIndex = face.sharedMesh.GetBlendShapeIndex("Blink");
            foreach (var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = skin.sharedMesh;
                if (!mesh || mesh.GetBlendShapeIndex("Billow") < 0) continue;
                coat = skin;
                billow = mesh.GetBlendShapeIndex("Billow");
                kneeFold = mesh.GetBlendShapeIndex("KneeFold");
                brake = mesh.GetBlendShapeIndex("Brake");
                sweepLeft = mesh.GetBlendShapeIndex("SweepL");
                sweepRight = mesh.GetBlendShapeIndex("SweepR");
                break;
            }
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            animator.runtimeAnimatorController = null;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Theo locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 7);
            standing = AddClip(idle, 0);
            walking = AddClip(walk, 1);
            running = AddClip(sprint, 2);
            if (CanCrouch)
            {
                lowIdle = AddClip(crouch, 3);
                creeping = AddClip(sneak, 4);
            }
            if (hesitate) startled = AddClip(hesitate, 5);
            AnimationPlayableOutput.Create(graph, "Theo", animator).SetSourcePlayable(mixer);
            graph.Play();
        }

        AnimationClipPlayable AddClip(AnimationClip clip, int index)
        {
            var input = AnimationClipPlayable.Create(graph, clip);
            input.SetApplyFootIK(false);
            graph.Connect(input, 0, mixer, index);
            return input;
        }

        public void ResetPose()
        {
            actionWeight = fold = 0;
            movement = runningWeight = idleTime = gaze = bank = pitch = 0;
            Foley.ResetSteps();
            phase = 0.12f;
            previousSpeed = blinkTime = catchWeight = pitchVelocity = 0;
            hem = hemVelocity = wake = Vector3.zero;
            trail = attention = 0f;
            lowTime = lowWeight = 0;
            reactions.Reset();
            Pose(0);
        }

        public void Step(float distance, float walkSpeed, float runSpeed, float turn, float angularSpeed, float dt, float posture = 0f)
        {
            reactions.Step(dt);
            lowWeight = CanCrouch ? posture : 0f;
            if (CanCrouch) lowTime = Mathf.Repeat(lowTime + dt, crouch.length);
            float speed = distance / dt;
            float acceleration = (speed - previousSpeed) / dt;
            previousSpeed = speed;
            float braking = Mathf.Clamp01(-acceleration / 12f);
            catchWeight = Mathf.Lerp(catchWeight, braking, 1f - Mathf.Exp(-(braking > catchWeight ? 22f : 9f) * dt));
            float pivot = Mathf.Clamp01(Mathf.Abs(angularSpeed) / 580f);
            float target = Mathf.Clamp01(Mathf.Max(speed / walkSpeed, pivot * 0.62f));
            float blend = 1f - Mathf.Exp(-(target < movement ? 18f : 27f) * dt);
            movement = Mathf.Lerp(movement, target, blend);
            runningWeight = Mathf.Lerp(runningWeight, Mathf.InverseLerp(walkSpeed, runSpeed, speed), blend);
            float stride = Mathf.Lerp(Mathf.Lerp(walkStride, runStride, runningWeight), sneakStride, lowWeight);
            // During slow starts, the idle blend shortens each step. Keep the feet moving.
            float cycles = distance / (stride * Mathf.Max(0.65f, movement));
            float advance = Mathf.Max(cycles, pivot * 1.55f * dt);
            // Finish the passing step at low speed. Hold the phase once settled.
            if (speed < walkSpeed * .72f && catchWeight > .08f && movement > .08f && pivot < .1f)
            {
                float toPlant = Mathf.Repeat(.04f - phase, .5f);
                if (toPlant < .27f) advance = Mathf.Max(advance, Mathf.Min(toPlant, 1.48f * dt));
            }
            Foley.Animate(phase, advance, distance, runningWeight, lowWeight);
            phase = Mathf.Repeat(phase + advance, 1f);
            blinkTime = Mathf.Repeat(blinkTime + dt, idle.length);
            idleTime = movement > .98f ? 0f : Mathf.Repeat(idleTime + dt, idle.length);
            float response = 1f - Mathf.Exp(-14f * dt);
            gaze = Mathf.Lerp(gaze, Mathf.Clamp(turn * .49f, -34f, 34f), 1f - Mathf.Exp(-22f * dt));
            float corner = Mathf.Clamp(angularSpeed / 510f, -1f, 1f);
            bank = Mathf.Lerp(bank, -corner * (3.4f + 5f * runningWeight), response);
            float lean = Mathf.Clamp01(acceleration / 9f) * 8f - catchWeight * 8f;
            pitch = Mathf.SmoothDamp(pitch, lean, ref pitchVelocity, .083f, Mathf.Infinity, dt);
            float look = 0f;
            if (focus)
            {
                Vector3 toBed = focus.position - transform.position;
                float bearing = Vector3.SignedAngle(body.forward, toBed, Vector3.up);
                float proximity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.4f, 4.5f, toBed.magnitude));
                look = Mathf.Clamp(bearing, -32f, 32f) * proximity * (1f - runningWeight);
            }
            attention = Mathf.Lerp(attention, look, 1f - Mathf.Exp(-5f * dt));
            // Hem response is independent of the scarf. Drive the shapes from actual
            // motion so a blocked character settles even with the stick held forward.
            float flutter = Mathf.Sin(phase * Mathf.PI * 4f - .8f);
            float air = Mathf.Clamp01(speed / runSpeed) * (.88f + .11f * flutter);
            Vector3 drag = new Vector3(air * (1 - catchWeight), catchWeight, corner);
            hem = Vector3.SmoothDamp(hem, drag, ref hemVelocity, .114f, Mathf.Infinity, dt);

            trail = Mathf.Lerp(trail, movement * (0.10f + 0.20f * runningWeight), 1f - Mathf.Exp(-7f * dt));
            wake = Vector3.Lerp(wake, -body.forward * trail, 1f - Mathf.Exp(-8f * dt));
            Pose(dt);
        }

        // Close quickly, then reopen a little more slowly.
        static float Blink(float time, float start)
        {
            float t = time - start;
            return Mathf.SmoothStep(0, 1, t / .052f) - Mathf.SmoothStep(0, 1, (t - .055f) / .092f);
        }

        void Pose(float dt)
        {
            standing.SetTime(idleTime);
            walking.SetTime(phase * walk.length);
            running.SetTime(phase * sprint.length);
            float fear = 0;
            if (hesitate && reactions.FearTime < hesitate.length)
            {
                float t = reactions.FearTime;
                startled.SetTime(t);
                float fade = Mathf.SmoothStep(0, 1, t / .11f) * Mathf.SmoothStep(0, 1, (hesitate.length - t) / .31f);
                // Give the feet back to the motor as soon as the player moves.
                fear = fade * (1 - .8f * movement) * (1 - runningWeight);
            }
            float upright = (1 - lowWeight) * (1 - fear);
            mixer.SetInputWeight(0, upright * (1f - movement));
            mixer.SetInputWeight(1, upright * movement * (1f - runningWeight));
            mixer.SetInputWeight(2, upright * movement * runningWeight);
            if (CanCrouch)
            {
                lowIdle.SetTime(lowTime);
                creeping.SetTime(phase * sneak.length);
                mixer.SetInputWeight(3, lowWeight * (1 - movement));
                mixer.SetInputWeight(4, lowWeight * movement);
            }
            mixer.SetInputWeight(5, (1 - lowWeight) * fear);
            if (action.IsValid())
            {
                for (int i = 0; i < 6; ++i)
                    mixer.SetInputWeight(i, mixer.GetInputWeight(i) * (1 - actionWeight));
                mixer.SetInputWeight(6, actionWeight);
            }
            graph.Evaluate(0);
            // Counter the extra reach of the legs halfway between the two poses.
            body.localPosition = bindOffset + Vector3.up * (.116f * lowWeight * (1 - lowWeight));

            // Breathing and the listening glance are authored in the idle action.
            // Only layer in the player's current steering and braking.
            float free = 1f - actionWeight;
            chest.localRotation *= Quaternion.Euler(pitch * free, gaze * 0.25f * free, bank * free);
            head.localRotation *= Quaternion.Euler((2f * movement + 8f * catchWeight - pitch * .42f) * free,
                (gaze * .75f + attention * (1f - Mathf.Abs(gaze) / 34f)) * free, -bank * .5f * free);
            if (actionWeight < .05f) reactions.Apply(gaze, Mathf.Max(lowWeight, movement), dt);
            if (coat)
            {
                if (kneeFold >= 0) coat.SetBlendShapeWeight(kneeFold, 100f * Mathf.Max(lowWeight, fold));
                float weight = 100f * hemMotion;
                coat.SetBlendShapeWeight(billow, weight * Mathf.Max(hem.x, lowWeight * .62f));
                if (brake >= 0) coat.SetBlendShapeWeight(brake, weight * hem.y);
                if (sweepLeft >= 0) coat.SetBlendShapeWeight(sweepLeft, weight * Mathf.Max(0, hem.z));
                if (sweepRight >= 0) coat.SetBlendShapeWeight(sweepRight, weight * Mathf.Max(0, -hem.z));
            }
            if (face && blinkIndex >= 0)
            {
                float closed = Blink(blinkTime, 1.87f) + Blink(blinkTime, 2.73f) + Blink(blinkTime, 5.60f);
                face.SetBlendShapeWeight(blinkIndex, Mathf.Max(closed, reactions.Blink) * 100f);
            }
            if (scarf)
            {
                cloth.SetVector(Right, body.right);
                cloth.SetVector(Anchor, head.position);
                cloth.SetVector(Wind, wake);
                scarf.SetPropertyBlock(cloth);
            }
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
