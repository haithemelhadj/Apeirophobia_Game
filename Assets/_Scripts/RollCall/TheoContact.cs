using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    // The case and the passage are independent of the room copies. Their coordinates
    // stay in the central room while Theo wraps, and the case retains its state.
    public sealed class TheoContact : MonoBehaviour
    {
        public AnimationClip reach, push, pull, climb, squeeze;
        public BoxCollider trunk, passage;
        public Transform latch, drawer;
        public BoxCollider drawerFront;
        public Renderer nearStack;
        static readonly int Cutaway = Shader.PropertyToID("_Cutaway");
        MaterialPropertyBlock fadeBlock;
        Renderer[] luggage;
        float[] fades;
        public float pushLimit = 1.35f;
        PaperSignal signal;
        Vector3 bedTarget;
        BoxCollider bin;
        bool touched, catching, sounded;
        System.Action onContact;
        Vector3 stepAway;
        public float AnswerFocus
        {
            get
            {
                if (action != Action.Answer) return 0;
                float t = elapsed - approachTime;
                return Ease(t, -.15f, 1.36f) * (1 - Ease(t, 2.06f, 3.13f));
            }
        }
        public bool Busy => action != Action.None;
        public bool Vaulting => bin != null;
        public string Prompt { get; private set; }
        public Vector3? PromptPoint { get; private set; }

        enum Action { None, Unlatch, Open, Close, Push, Climb, Squeeze, Bed, Answer }
        Action action;
        TheoMotor motor;
        TheoGait gait;
        Animator model;
        Transform left, right;
        Vector3 home, drawerHome, latchHome;
        Vector3 start, mark, axis, caseStart;
        float yaw, heading, approachTime, elapsed, progress, release;
        const float DrawerStep = .205f;
        bool unlocked, opened, releasing;
        AnimationClip clip;
        const float DrawerTravel = .25f;
        const float EndDistance = .754f;
        const float SlipDistance = 1.56f;

        public void Initialize(TheoMotor controller, TheoGait pose, Animator animator)
        {
            fadeBlock = new MaterialPropertyBlock();
            luggage = trunk.transform.parent.GetComponentsInChildren<Renderer>();
            fades = new float[luggage.Length];
            signal = GetComponent<PaperSignal>();
            motor = controller;
            gait = pose;
            model = animator;
            left = model.GetBoneTransform(HumanBodyBones.LeftHand);
            right = model.GetBoneTransform(HumanBodyBones.RightHand);
            home = trunk.transform.position;
            latchHome = latch.localPosition;
            drawerHome = drawer.localPosition;
        }

        // Keep the direct path visible from both cameras. Cast toward Theo's shins
        // as well as his face so the foreground case clears during the sideways shuffle.
        public void UpdateVisibility(Camera view, float dt)
        {
            Vector3 eye = view.transform.position;
            Vector3 low = transform.position + Vector3.up * .21f - eye;
            Vector3 high = low + Vector3.up * .58f;
            Ray feet = new Ray(eye, low);
            Ray head = new Ray(eye, high);
            for (int i = 0; i < luggage.Length; ++i)
            {
                var part = luggage[i];
                bool isCase = part.transform.IsChildOf(trunk.transform);
                Bounds b = isCase ? trunk.bounds : part.bounds;
                b.Expand(new Vector3(.02f, .025f, .61f));
                bool blocked = (b.IntersectRay(feet, out float d) && d < low.magnitude - .05f)
                            || (b.IntersectRay(head, out d) && d < high.magnitude - .05f);
                if (isCase && (action != Action.None || Mathf.Abs(transform.position.z - trunk.transform.position.z) > .62f))
                    blocked = false;
                if (!isCase && action == Action.Squeeze) blocked = false;
                float fade = Mathf.MoveTowards(fades[i], blocked ? 1 : 0, dt * 9);
                if (fade == fades[i]) continue;
                fades[i] = fade;
                fadeBlock.SetFloat(Cutaway, fade);
                part.SetPropertyBlock(fadeBlock);
            }
        }

        public void ResetProps()
        {
            onContact = null;
            trunk.transform.position = home;
            latch.localPosition = latchHome;
            drawer.localPosition = drawerHome;
            drawerFront.enabled = unlocked = opened = false;
            Finish();
            Physics.SyncTransforms();
        }

        void Finish()
        {
            if (bin) bin.enabled = true;
            bin = null;
            trunk.enabled = passage.enabled = true;
            action = Action.None;
            Prompt = null;
        }

        void OnDisable()
        {
            if (luggage != null)
                foreach (var part in luggage) if (part) part.SetPropertyBlock(null);
            if (bin) bin.enabled = true;
            if (trunk) trunk.enabled = true;
            if (passage) passage.enabled = true;
        }

        public bool UnderBird => trunk.transform.position.z >= home.z + pushLimit - .085f;
        bool CanPush => trunk.transform.position.z < home.z + pushLimit - .001f;

        public bool Tick(Keyboard keys, float dt, bool hasKey)
        {
            Prompt = null;
            PromptPoint = null;
            if (dt <= 0) return action != Action.None;
            if (action != Action.None)
            {
                Play(dt, keys != null && keys.fKey.isPressed);
                return true;
            }
            if (motor.CrouchAmount > 0 || keys == null) return false;
            bool use = keys.eKey.wasPressedThisFrame;
            Vector3 pos = transform.position;
            Vector3 gap = pos - passage.transform.position;
            if (Mathf.Abs(gap.x) < .39f && Mathf.Abs(gap.z) >= .47f && Mathf.Abs(gap.z) < 1.16f)
            {
                PromptPoint = passage.transform.position + Vector3.up*.62f;
                Prompt = "E    Squeeze through";
                if (use) Begin(Action.Squeeze, squeeze, -Mathf.Sign(gap.z));
                return action != Action.None;
            }

            Vector3 offset = pos - trunk.transform.position;
            float side = -Mathf.Sign(offset.z);
            float distance = Mathf.Abs(offset.z);
            if (Mathf.Abs(offset.x) > .49f || distance < .53f || distance > 1.18f + (opened ? DrawerTravel : 0)) return false;
            PromptPoint = new Vector3(trunk.bounds.center.x,trunk.bounds.max.y,trunk.bounds.center.z);
            if (!unlocked && !hasKey)
            {
                Prompt = "Locked. Where did I hide the key?";
                return false;
            }
            if (side < 0)
            {
                if (opened) { Prompt = "Close the drawer on the other side."; return false; }
                Prompt = !unlocked ? "The keyhole is on the other side." : signal && signal.CanCatch ? "Space    Climb up for the bird" : "Space    Climb over";
            }
            else if (!unlocked)
            {
                Prompt = "E    Unlock the green trunk";
                if (use) Begin(Action.Unlatch, reach, side);
                return action != Action.None;
            }
            else if (opened)
            {
                Prompt = "E    Close drawer";
                if (use) Begin(Action.Close, pull, side);
                return action != Action.None;
            }
            else
            {
                Prompt = signal && signal.CanCatch ? "Space    Climb up for the bird" :
                    signal && signal.Stage == PaperSignal.Chapter.Lowered ?
                    "Hold F   Push     Space   Climb over" :
                    "E   Pull drawer"
                    + (CanPush ? "     Hold F   Push" : "") + "     Space   Climb over";
                if (use) Begin(Action.Open, pull, side);
                else if (CanPush && keys.fKey.isPressed) Begin(Action.Push, push, side);
            }
            if (unlocked && action == Action.None && keys.spaceKey.wasPressedThisFrame)
                Begin(Action.Climb, climb, side);
            return action != Action.None;
        }

        // Keep the same climb trajectory and hand contacts on the library bins.
        public void Vault(BoxCollider obstacle, float side)
        {
            Begin(Action.Climb, climb, side);
            catching = false;
            bin = obstacle;
            caseStart = obstacle.transform.position;
            caseStart.x = Mathf.Clamp(start.x,bin.bounds.min.x+.26f,bin.bounds.max.x-.26f);
            mark = caseStart - axis * EndDistance;
            approachTime = Mathf.Max(.18f,Vector3.Distance(start,mark) / 1.18f,
                Mathf.Abs(Mathf.DeltaAngle(yaw, heading)) / 580f);
        }

        // Two hands follow the turning leaf. Keep the push pose under load
        // while the player listens, instead of looping the whole push clip.
        public void BraceDoor(Vector3 mark,Vector3 handle,float heading,float strength,float travel,float wait,float dt)
        {
            float phase=travel*.58f+.11f+.018f*Mathf.Sin(wait*3);
            gait.SampleAction(push,phase*push.length,strength);
            Vector3 target=Vector3.MoveTowards(transform.position,mark,dt*1.95f);
            motor.FollowContact(target,Mathf.MoveTowardsAngle(model.transform.eulerAngles.y,heading,dt*510f),dt,false);
            float grip=strength*Mathf.Clamp01(1-Vector3.Distance(target,mark)*3);
            Vector3 side=model.transform.right*.108f;
            Pin(left,handle-side,grip);
            Pin(right,handle+side,grip);
            if (wait>0)
            {
                var head=model.GetBoneTransform(HumanBodyBones.Head);
                float listen=Ease(wait,.32f,1.15f)*(1-Ease(wait,4.17f,5.4f));
                head.Rotate(Vector3.up,-53f*listen,Space.World);
            }
        }

        // The climb clip supplies the weight transfer. Match the handholds on the fixed ladder.
        public void SampleLadder(Vector3 basePoint,float phase)
        {
            float weight=Ease(phase,0,.14f)*(1-Ease(phase,.74f,1));
            gait.SampleAction(climb,Mathf.Lerp(.09f,.66f,phase)*climb.length,weight);
            float rung=Mathf.Clamp((transform.position.y+.67f-basePoint.y-.112f)/.214f,1,5);
            Vector3 bar=basePoint+Vector3.up*(.112f+Mathf.Floor(rung)*.214f);
            Pin(left,bar-Vector3.right*.126f,weight);
            Pin(right,bar+Vector3.right*.126f+(rung<5?Vector3.up*.214f:Vector3.zero),weight);
        }

        public void ReleaseDoor() => gait.SampleAction(push,0,0);

        public void StartBed(Vector3 target, bool answer) => StartReach(target, signal.TouchBed, answer);

        public void StartReach(Vector3 target, System.Action contact = null, bool answer = false, Vector3 stepBack = default,
            float approachSide = 1f, bool careful = false)
        {
            onContact = contact;
            stepAway = stepBack;
            Begin(answer ? Action.Answer : Action.Bed, reach, 1);
            bedTarget = target;
            heading = answer ? -35 : -90 * approachSide;
            mark = target + Vector3.right * (.306f * approachSide);
            mark.y = start.y;
            // SmoothStep peaks at 1.5 times the average speed. Keep a careful
            // reach below the run threshold even at the midpoint of the step.
            float approachSpeed = careful ? motor.walkSpeed / 1.5f : 1.28f;
            approachTime = Mathf.Max(.23f, Vector3.Distance(mark, start) / approachSpeed,
                Mathf.Abs(Mathf.DeltaAngle(yaw, heading)) / 580f);
        }

        void Begin(Action next, AnimationClip motion, float side)
        {
            start = transform.position;

            caseStart = trunk.transform.position;
            axis = Vector3.forward * side;
            bool slip = next == Action.Squeeze;
            float distance = next == Action.Push ? .713f : next == Action.Open || next == Action.Close ? .712f : EndDistance;
            mark = slip ? passage.transform.position - axis * (SlipDistance * .5f)
                        : caseStart - axis * (distance + (opened ? DrawerStep : 0));
            mark.y = start.y;
            yaw = model.transform.eulerAngles.y;
            heading = slip ? 90f : side > 0 ? 0f : 180f;
            approachTime = Mathf.Max(.18f, Vector3.Distance(mark, start) / 1.18f,
                Mathf.Abs(Mathf.DeltaAngle(yaw, heading)) / 580f);
            action = next;
            clip = motion;
            elapsed = progress = release = 0;
            releasing = touched = sounded = false;
            catching = next == Action.Climb && signal && signal.CanCatch;
            Prompt = "";
        }

        static float Ease(float t, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void Play(float dt, bool holding)
        {
            Prompt = "";
            elapsed += dt;
            if (elapsed < approachTime)
            {
                float s = Ease(elapsed, 0, approachTime);
                motor.FollowContact(Vector3.Lerp(start, mark, s), Mathf.LerpAngle(yaw, heading, s), dt, true);
                return;
            }

            float seconds = elapsed - approachTime;
            if (action == Action.Answer)
            {
                RaiseHand(seconds, dt);
                return;
            }
            // Follow the withdrawal with a footstep so a reach into a recess
            // returns Theo to the aisle before the player steers him again.
            if (action == Action.Bed && stepAway != Vector3.zero && seconds >= clip.length)
            {
                float step = Ease(seconds - clip.length, 0, .54f);
                motor.FollowContact(mark + stepAway * step, heading + 30 * step, dt, true);
                if (step >= 1) Finish();
                return;
            }
            float t = Mathf.Clamp01(seconds / clip.length);
            float weight = Ease(t, 0, .13f) * (1 - Ease(t, .86f, 1));
            Vector3 target = mark;
            float phase = t, grip = 0, spread = 0, fold = 0;
            Vector3 anchor = Vector3.zero;
            bool complete = t >= 1 && (action != Action.Bed || stepAway == Vector3.zero);
            if (!sounded && t >= .36f && action != Action.Bed)
            {
                sounded = true;
                if (action == Action.Unlatch) gait.Foley.Click();
                if (action == Action.Open || action == Action.Close || action == Action.Push) gait.Foley.Slide();
                if (action == Action.Squeeze || action == Action.Climb) gait.Foley.Cloth(.45f);
            }
            switch (action)
            {
                case Action.Bed:
                    anchor = bedTarget + Vector3.right * (heading > 0 ? -.042f : .042f);
                    if (signal.Carrying || signal.Stage == PaperSignal.Chapter.Replied)
                    {
                        anchor += new Vector3(0, .082f, .18f);
                        signal.Offer(Ease(t, .04f, .38f) * (1 - Ease(t, .66f, .96f)));
                    }
                    grip = Ease(t, .16f, .42f) * (1 - Ease(t, .62f, .83f));
                    if (!touched && t >= .5f)
                    {
                        touched = true;
                        onContact?.Invoke();
                        onContact = null;
                    }
                    break;
                case Action.Unlatch:
                    latch.localPosition = latchHome + Vector3.up * (.047f * Ease(t, .41f, .62f));
                    grip = Ease(t, .23f, .43f) * (1 - Ease(t, .62f, .8f));
                    anchor = caseStart + new Vector3(0, .487f + latch.localPosition.y, -.449f);
                    if (complete) unlocked = true;
                    break;
                case Action.Open:
                case Action.Close:
                    if (action == Action.Close) phase = 1 - t;
                    float open = Ease(phase, .29f, .73f);
                    drawerFront.enabled = false;
                    drawer.localPosition = drawerHome + Vector3.back * (DrawerTravel * open);
                    target -= axis * (DrawerStep * (open - (action == Action.Close ? 1 : 0)));
                    anchor = caseStart + new Vector3(0, .401f, -.522f - DrawerTravel * open);
                    spread = .079f;
                    grip = Ease(phase, .09f, .27f) * (1 - Ease(phase, .76f, .94f));
                    if (complete)
                    {
                        drawerFront.enabled = opened = action == Action.Open;
                        if (opened && signal) signal.DrawerOpened();
                    }
                    break;
                case Action.Push:
                    if (!holding || !CanPush) releasing = true;
                    if (releasing) release = Mathf.Min(.21f, release + dt);
                    else progress = Mathf.Min(home.z + pushLimit - caseStart.z,
                        progress + dt * (.42f / clip.length) * Ease(seconds, .18f, .37f));
                    trunk.transform.position = caseStart + axis * progress;
                    target += axis * progress;
                    weight = Ease(seconds, 0, .23f) * (1 - Ease(release, 0, .21f));
                    grip = weight;
                    phase = Mathf.Repeat(progress / .42f, 1);
                    anchor = trunk.transform.position - axis * .489f + Vector3.up * .48f;
                    spread = .13f;
                    complete = release >= .21f;
                    break;
                case Action.Climb:
                    if (bin) bin.enabled = false;
                    else trunk.enabled = false;
                    if (catching)
                    {
                        // Pause over the lid while Theo reaches for the thread.
                        t = phase = Mathf.Clamp01((seconds - Mathf.Clamp(seconds - clip.length * .52f, 0, .74f)) / clip.length);
                        weight = Ease(t, 0, .13f) * (1 - Ease(t, .86f, 1));
                        complete = t >= 1;
                    }
                    float lift = .422f * Ease(t, .127f, .32f) + .139f * Ease(t, .32f, .46f) - .561f * Ease(t, .713f, .875f);
                    float along = .395f * Ease(t, .165f, .419f) + .46f * Ease(t, .395f, .625f)
                                + .653f * Ease(t, .611f, .877f);
                    target += axis * along + Vector3.up * lift;
                    anchor = caseStart - axis * .412f + Vector3.up * .602f;
                    grip = Ease(t, .035f, .14f) * (1 - Ease(t, .33f, .424f));
                    spread = .149f;
                    fold = .8f * (Ease(t, .065f, .2f) - Ease(t, .43f, .55f));
                    break;
                case Action.Squeeze:
                    passage.enabled = false;
                    float crossing = Mathf.Clamp01(seconds / (clip.length * 4));
                    weight = Ease(crossing, 0, .072f) * (1 - Ease(crossing, .92f, 1));
                    float travel = crossing * 4f;
                    phase = Mathf.Repeat(travel * axis.z, 1);
                    target += axis * (SlipDistance * crossing);
                    // Trail one hand along the low case while passing its edge.
                    float front = nearStack.bounds.min.x;
                    float edge = Mathf.Abs(target.z - nearStack.bounds.center.z);
                    grip = weight * (1f - Ease(edge, .22f, .40f));
                    anchor = new Vector3(front - .025f, nearStack.bounds.max.y - .065f, target.z - .139f);
                    complete = crossing >= 1;
                    break;
            }
            gait.SampleAction(clip, phase * clip.length, weight, fold);
            motor.FollowContact(target, heading, dt, false);
            if (grip > 0)
            {
                Vector3 lateral = model.transform.right * spread;
                if (spread > 0) Pin(left, anchor - lateral, grip);
                Pin(right, anchor + lateral, grip);
            }
            if (catching)
            {
                float pick = seconds - clip.length * .52f;
                float amount = Ease(pick, -.12f, .29f) * (1 - Ease(pick, .43f, .77f));
                if (amount > 0)
                {
                    var head = model.GetBoneTransform(HumanBodyBones.Head);
                    head.localRotation *= Quaternion.Euler(-20f * amount, axis.z * 27f * amount, 0);
                    Pin(axis.z > 0 ? right : left, signal.Target, amount);
                }
                if (!touched && pick >= .35f)
                {
                    touched = true;
                    signal.TakeBird();
                }
            }
            if (action == Action.Squeeze && axis.z < 0)
            {
                var head = model.GetBoneTransform(HumanBodyBones.Head);
                head.Rotate(Vector3.up, 78f * weight, Space.World);
            }
            if (complete)
            {
                if (action == Action.Squeeze && signal) signal.SlippedThrough();
                Finish();
            }
        }

        // Keep his feet planted. The wrist falters before he commits to the answer.
        void RaiseHand(float t, float dt)
        {
            if (!touched)
            {
                touched = true;
                signal.DrawBreath();
            }
            if (!releasing && t >= .83f)
            {
                releasing = true;
                signal.GiveName();
            }
            if (!signal.Answered && t >= 2.08f) signal.Answer();

            motor.FollowContact(mark, heading, dt, false);
            float shy = Ease(t, 0, .34f) * (1 - Ease(t, .61f, 1.45f));
            float reachUp = Ease(t, .53f, 1.06f) * .48f - Ease(t, 1.07f, 1.31f) * .09f
                          + Ease(t, 1.37f, 1.94f) * .61f;
            float lift = reachUp * (1 - Ease(t, 2.42f, 3.06f));
            var head = model.GetBoneTransform(HumanBodyBones.Head);
            var chest = model.GetBoneTransform(HumanBodyBones.Chest);
            chest.localRotation *= Quaternion.Euler(7 * shy - 4 * lift, 0, -3 * lift);
            head.localRotation *= Quaternion.Euler(14 * shy - 10 * lift, 8 * lift, 3 * shy);
            var elbow = right.parent;
            var upper = elbow.parent;
            Vector3 side = model.transform.right, front = model.transform.forward;
            Vector3 upperDirection = side * .63f + front * .86f + Vector3.up * Mathf.Lerp(-1.45f, .91f, lift);
            Vector3 forearmDirection = Vector3.up + side * .19f + front * .43f;
            Aim(upper, elbow, upperDirection, Ease(lift, 0, .88f));
            Aim(elbow, right, forearmDirection, Ease(lift, 0, .65f));
            if (t >= 3.13f) Finish();
        }

        static void Aim(Transform joint, Transform child, Vector3 direction, float amount)
        {
            var rotation = Quaternion.FromToRotation(child.position - joint.position, direction);
            joint.rotation = Quaternion.Slerp(Quaternion.identity, rotation, amount) * joint.rotation;
        }

        // Solve shoulder and elbow against the actual prop after humanoid retargeting.
        static void Pin(Transform wrist, Vector3 anchor, float weight)
        {
            Transform elbow = wrist.parent, arm = elbow.parent;
            Vector3 line = Vector3.Lerp(wrist.position, anchor, weight) - arm.position;
            float upper = Vector3.Distance(arm.position, elbow.position);
            float lower = Vector3.Distance(elbow.position, wrist.position);
            float length = Mathf.Clamp(line.magnitude, Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
            Vector3 direction = line.normalized;
            Vector3 pole = Vector3.ProjectOnPlane(elbow.position - arm.position, direction).normalized;
            float along = (upper * upper + length * length - lower * lower) / (2 * length);
            Vector3 bend = direction * along + pole * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            arm.rotation = Quaternion.FromToRotation(elbow.position - arm.position, bend) * arm.rotation;
            Vector3 end = arm.position + direction * length;
            elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, end - elbow.position) * elbow.rotation;
        }
    }
}
