using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    [RequireComponent(typeof(CharacterController), typeof(AudioSource))]
    [RequireComponent(typeof(TheoMotor), typeof(TheoCamera))]
    [RequireComponent(typeof(TheoContact), typeof(PaperSignal))]
    public sealed class RollCall : MonoBehaviour
    {
        public DormitoryPass room;
        public Camera view;
        public Animator theo;
        public Font lettering, schoolPrint;
        public LibraryThreshold library;
        public ClosedStacks stacks;
        public CopyRoom copyRoom;
        public CounterweightRoom balance;
        public PromisePassage promise;
        public NightRounds rounds;
        public DormitoryKeepsakes keepsakes;
        [Min(8)] public float length = 18f;

        public int Pass { get; private set; }
        public bool Answered { get; private set; }
        public bool Finished { get; private set; }

        DormitoryPass before, after;
        CharacterController motor;
        TheoMotor movement;
        TheoCamera orbit;
        TheoGait gait;
        TheoContact contact;
        PaperSignal signal;
        FoldedLetter letter;
        SchoolHud hud;
        AudioSource sounds;
        public AudioClip[] escapement;
        AudioSource clockSound;
        int clockBeat;
        System.Random mechanism;
        Vector3 spawn;
        float startTime, clockTime;
        bool heardClock, emptyNeighbours, leavingFirstBed;
        readonly Plane[] cameraPlanes = new Plane[6];
        Bounds previousBedBounds;
        GUIStyle title, text;

        DemoMenu menu;
        DemoRoom loaded;
        BoxCollider returnLimit;
        bool PastArchive => loaded>=DemoRoom.Promise;

        // A save records a stable entrance. No in-flight poses, enemy timers
        // or scene object IDs survive between sessions.
        DemoRoom Progress()
        {
            if (promise.landing.Stage!=ClockworkLanding.Beat.Dormant) return DemoRoom.Tower;
            if (promise.wall.Stage!=ListeningWall.Beat.Dormant) return DemoRoom.Wall;
            if (promise.lift.Stage!=EmptyLift.Beat.Dormant) return DemoRoom.Lift;
            if (promise.pumps.Stage!=DrownedPump.Beat.Dormant) return DemoRoom.Pump;
            if (promise.boiler.Stage!=BankedFire.Beat.Cold) return DemoRoom.Fire;
            if (promise.Stage==PromisePassage.Beat.Hall) return DemoRoom.Hall;
            if (promise.Stage!=PromisePassage.Beat.Archive) return DemoRoom.Promise;
            if (stacks.Stage!=ClosedStacks.Passage.Shut) return DemoRoom.Stacks;
            return Answered && transform.position.z>length ? DemoRoom.Library : DemoRoom.Dorm;
        }

        internal void BeginAt(DemoRoom entry)
        {
            loaded=entry;
            if(returnLimit) returnLimit.enabled=false;
            orbit.ReturnToSide();
            ResetRun();
            if(entry==DemoRoom.Dorm) return;

            signal.ResumePresent();
            Answered=true;
            Vector3 arrival=new Vector3(0,.02f,length+.72f);
            if(entry==DemoRoom.Stacks)
            {
                library.ResumeStacks();
                arrival.z=library.end.position.z+.12f;
            }
            if(PastArchive)
            {
                // The service rooms share the library's root, including
                // their floors and the Keeper's animation graph.
                library.aisle.SetActive(true);
                arrival=promise.ResumeAt(entry);
            }
            MoveOrigin(arrival);
            if(entry==DemoRoom.Stacks) stacks.Enter();
            if(entry==DemoRoom.Tower) return;
            // On a cold load the previous room is unsolved. Close the route
            // behind Theo, clear of the new room's own collision and patrols.
            if(!returnLimit)
            {
                returnLimit=new GameObject("Checkpoint return limit").AddComponent<BoxCollider>();
                returnLimit.transform.SetParent(promise.transform,true);
                returnLimit.size=new Vector3(11,4,.1f);
            }
            returnLimit.transform.position=arrival+new Vector3(0,1,-.69f);
            returnLimit.enabled=true;
        }

        internal void FinalKnock(int index)
        {
            sounds.panStereo=.28f;
            sounds.PlayOneShot(index==0?signal.railTap:signal.hollowTap,index==0?.59f:.49f);
            if(index==1) gait.CheckShoulder(-1);
        }

        internal void EndPose(float dt)
        {
            if(dt>0) movement.FollowContact(transform.position,-90,dt,false);
        }

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            sounds = GetComponent<AudioSource>();
            movement = GetComponent<TheoMotor>();
            orbit = GetComponent<TheoCamera>();
            gait = GetComponent<TheoGait>();
            movement.Initialize(theo);
            contact = GetComponent<TheoContact>();
            if (contact) contact.Initialize(movement, gait, theo);
            signal = GetComponent<PaperSignal>();
            signal.Initialize(contact, theo, gait);
            keepsakes.Initialize(theo,room,length,ShowRoom);
            hud = new SchoolHud(schoolPrint,lettering);
            letter = new FoldedLetter(lettering,schoolPrint);
            orbit.Initialize(view);
            spawn = transform.position;
            before = Instantiate(room, room.transform.position - length * Vector3.forward, room.transform.rotation);
            after = Instantiate(room, room.transform.position + length * Vector3.forward, room.transform.rotation);
            var seat = after.waitingChair.GetComponent<BoxCollider>();
            previousBedBounds = new Bounds(seat.transform.TransformPoint(seat.center), Vector3.zero);
            foreach (var part in after.firstBed.GetComponentsInChildren<Renderer>(true))
                previousBedBounds.Encapsulate(part.bounds);
            clockSound = new GameObject("Escapement").AddComponent<AudioSource>();
            clockSound.transform.SetParent(room.transform);
            clockSound.playOnAwake = false;
            clockSound.spatialBlend = 1;
            clockSound.dopplerLevel = 0;
            clockSound.minDistance = 18f;
            clockSound.outputAudioMixerGroup = sounds.outputAudioMixerGroup;
            library.Initialize(lettering, schoolPrint, signal, gait, theo);
            stacks.Initialize(gait, library.readingRoom,library.rules);
            copyRoom.Initialize(gait,library.shift);
            balance.Initialize(gait,signal);
            promise.Initialize(gait,contact,movement);
            menu=new DemoMenu(this,orbit,signal);
        }

        void SetView()
        {
            library.SetView(orbit.SideView);
            library.shift.View(orbit.SideView);
            stacks.SetView(orbit.SideView);
            copyRoom.SetView(orbit.SideView);
            balance.SetView(orbit.SideView);
            promise.View(orbit.SideView);
            room.SetSideView(orbit.SideView);
            before.SetSideView(orbit.SideView);
            after.SetSideView(orbit.SideView);
        }

        void ResetRun()
        {
            Pass = 0;
            Answered = Finished = false;
            heardClock = emptyNeighbours = leavingFirstBed = false;
            sounds.Stop();
            sounds.panStereo=0;
            library.ResetAisle(after);
            stacks.ResetPassage();
            copyRoom.ResetRoom();
            balance.ResetRoom();
            promise.ResetPassage();
            signal.Restart();
            letter.Lower();
            rounds.ResetRounds(MoveOrigin);
            keepsakes.Restart();
            if (contact) contact.ResetProps();
            movement.ResetPose();
            orbit.ResetView();
            SetView();
            clockTime = 0;
            clockSound.Stop();
            clockBeat = 0;
            mechanism = new System.Random(21);
            startTime = Time.time;
            MoveOrigin(spawn);
        }

        void MoveOrigin(Vector3 position) => Relocate(position, false);

        void Relocate(Vector3 position, bool seam)
        {
            if (seam) orbit.CrossSeam(position.z - transform.position.z);
            else orbit.CutToPlayer();
            // Update both neighbours before rendering. Preserve any overshoot and camera orbit.
            motor.enabled = false;
            transform.position = position;
            motor.enabled = true;
            ShowRoom();
            Physics.SyncTransforms();
        }

        void ShowRoom()
        {
            // The third pickup changes only the view through the doors. A patrol
            // reset can also call MoveOrigin, so commit the return only on a real crossing.
            int current = signal.Room == 0 && keepsakes.Returned ? 1 : signal.Room;
            int next = signal.NextRoomEmpty ? 2 : current == 0 && keepsakes.AllFound ? 1 : current;
            keepsakes.gameObject.SetActive(current < 2);
            keepsakes.ShowPreviews(next < 2);
            before.Show(next, false);
            room.Show(current, Answered);
            after.Show(leavingFirstBed && next == 1 ? 0 : next, false);
            if (Answered && !PastArchive) library.Open(after);
        }

        void Update()
        {
            // In Play Mode, undoing a scene edit can remove native components mid-frame.
            if (!movement || !orbit)
            {
                enabled = false;
                Cursor.lockState = CursorLockMode.None;
                return;
            }
            var keys = Keyboard.current;
            if (menu.Tick(keys,signal.Reading || library.Inspecting)) return;
            menu.Record(Progress());
            if (library.Inspect(keys,contact)) return;
            float dt = Time.deltaTime;
            signal.Tick(dt);
            AdvanceClock(dt);
            // Make the far side of either doorway empty before it can enter the frame.
            if (!emptyNeighbours && signal.NextRoomEmpty)
            {
                ShowRoom();
                emptyNeighbours = true;
            }
            if (signal.Reading) letter.UpdateReading(keys,true);
            if (signal.HandleNote(keys))
            {
                if (!signal.Reading) letter.Lower();
                return;
            }
            bool previous = orbit.SideView;
            orbit.ReadOrbit(dt);
            if (previous != orbit.SideView) SetView();
            Vector2 input = keys == null ? Vector2.zero :
                new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                            keys.wKey.ReadValue() - keys.sKey.ReadValue());
            gait.focus = Answered ? library.readingRoom.Focus : signal.Room == 2 ? room.theoBed : null;
            bool crouch = keys != null && (keys.cKey.isPressed || keys.leftCtrlKey.isPressed);
            bool seeking = signal.Stage == PaperSignal.Chapter.Sealed;
            bool acting = contact.Tick(keys, dt, keepsakes.HasKey);
            if (!Answered && rounds.Tick(movement,contact,(seeking && keepsakes.OnWatch) || signal.Carrying,dt)) return;
            if (seeking && keepsakes.Tick(transform.position,keys,contact,!acting && !crouch && movement.CrouchAmount == 0,dt)) return;
            if (!acting && !crouch && movement.CrouchAmount == 0) acting = signal.TryBed(keys);
            if (!Answered && signal.Answered)
            {
                Answered = true;
                ShowRoom();
            }
            if (Answered)
            {
                room.Daybreak(signal.Daylight);
                if (promise.Tick(transform.position,PastArchive || library.shift.Finished,keys,
                    !acting && !crouch && movement.CrouchAmount==0,orbit.SideView,dt,MoveOrigin)) return;
                if(PastArchive)
                {
                    if(!acting) Walk(input,keys,crouch,dt);
                    return;
                }
                if (library.Watch(transform.position, movement.CrouchAmount, dt, contact, keys))
                {
                    movement.ResetPose();
                    MoveOrigin(library.shift.Active ? library.shift.Retry :
                        library.rules.Active ? library.rules.RetryAt(stacks.arch) :
                        new Vector3(0,.02f,library.shelf.position.z+.57f));
                    gait.Hesitate();
                }
                if (!library.Returning && library.shift.Interact(transform.position,keys,contact,
                    !acting && !crouch && movement.CrouchAmount==0)) return;
                if (!library.Returning && library.rules.Interact(transform.position,keys,contact,
                    !acting && !crouch && movement.CrouchAmount==0)) return;
                if (!library.Returning && !acting &&
                    library.routes.Traverse(transform.position,keys,contact,movement,stacks.Stage)) return;
                if (library.Returning || library.Walk(transform,keys,contact,!acting && !crouch && movement.CrouchAmount == 0)) return;
                if (copyRoom.Stage == CopyRoom.Passage.Clear &&
                    balance.Tick(transform.position,keys,contact,!acting && !crouch && movement.CrouchAmount == 0,dt))
                    return;
            }
            if (acting)
            {
                return;
            }
            Walk(input,keys,crouch,dt);
        }

        void Walk(Vector2 input, Keyboard keys, bool crouch, float dt)
        {
            if(promise.Complete)
            {
                Finished=true;
                menu.Finale();
                return;
            }
            if (keys != null && keys.qKey.wasPressedThisFrame)
                gait.CheckShoulder(Vector3.Dot(theo.transform.right, view.transform.position - transform.position));
            movement.Step(input, keys != null && keys.leftShiftKey.isPressed, orbit.Yaw, dt, crouch);

            if(PastArchive) return;
            Vector3 pos = transform.position;
            float localZ = pos.z - room.transform.position.z;
            if (localZ >= length || localZ < 0f)
            {
                int direction = localZ >= length ? 1 : -1;
                if (Answered && direction == 1)
                {
                    if (library.ReachStacks(transform)) stacks.Enter();
                    bool glance = keys != null && keys.qKey.isPressed;
                    bool turned = theo.transform.forward.z < -.62f || (!orbit.SideView && view.transform.forward.z < -.62f);
                    float jump = stacks.Advance(pos, movement, glance || turned, dt);
                    if (jump > 0) Relocate(pos - Vector3.forward * jump, true);
                    if (stacks.Complete) copyRoom.Advance(pos, movement, dt);
                    return;
                }
                Pass += direction;
                // The left exit leaves the old bed just inside the right edge of the
                // camera. Walking straight back while it is in view retraces that step.
                bool retracing = leavingFirstBed && direction > 0;
                leavingFirstBed = direction < 0 && keepsakes.AllFound && !keepsakes.Returned;
                keepsakes.CrossThreshold(retracing);
                signal.CrossThreshold();
                Relocate(pos - Vector3.forward * (length * direction), true);
                pos = transform.position;
            }

        }

        void AdvanceClock(float dt)
        {
            if (!Answered && !signal.HoldClock)
            {
                clockTime += dt;
                float angle = 6.5f * Mathf.Cos(clockTime * Mathf.PI);
                before.Swing(angle);
                room.Swing(angle, signal.MobileSway);
                after.Swing(angle);
                UpdateClock(transform.position);
            }
            else
            {
                // The paper mobile can move independently during the second knock.
                room.Swing(6.5f * Mathf.Cos(clockTime * Mathf.PI), signal.MobileSway);
                if (clockSound.isPlaying) clockSound.Stop();
            }
        }

        void UpdateClock(Vector3 pos)
        {
            if (!room.pendulum || escapement == null || escapement.Length == 0) return;
            Vector3 source = room.pendulum.position;
            source.z += length * Mathf.Round((pos.z - source.z) / length);
            clockSound.transform.position = source;
            float range = Vector3.ProjectOnPlane(source - pos, Vector3.up).magnitude;
            // The orbit and side cameras sit at different distances. Use Theo for the gain.
            float near = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(1.15f, 6.6f, range));
            clockSound.volume = .16f * near * near;
            if (range > 5f) heardClock = false;
            int beat = Mathf.FloorToInt(clockTime);
            if (beat == clockBeat) return;
            clockBeat = beat;
            // Match the two pallet faces to the alternating extremes of the swing.
            int index = (beat % 2 + 2 * mechanism.Next(2)) % escapement.Length;
            clockSound.pitch = .95f + .07f * (float)mechanism.NextDouble();
            clockSound.PlayOneShot(escapement[index]);
            if (!heardClock && range < 2.55f)
            {
                gait.HearSound(source, 3f, .24f);
                heardClock = true;
            }
        }

        void LateUpdate()
        {
            if (menu==null || menu.CameraOwnsFrame()) return;
            if (!library.Inspecting && !signal.Reading && orbit && movement) orbit.Follow(movement, Time.deltaTime);
            if (leavingFirstBed)
            {
                GeometryUtility.CalculateFrustumPlanes(view, cameraPlanes);
                if (!GeometryUtility.TestPlanesAABB(cameraPlanes, previousBedBounds))
                {
                    leavingFirstBed = false;
                    after.Show(1, false);
                }
            }
            if (contact && contact.enabled) contact.UpdateVisibility(view, Time.deltaTime);
            if (Answered && !PastArchive)
            {
                library.routes.ShowPath(view.transform,transform.position,Time.deltaTime);
                library.shift.Follow();
                library.keeper.Reveal(transform.position,Time.deltaTime);
            }
        }

        void OnDestroy()
        {
            menu?.Dispose();
            if (clockSound) Destroy(clockSound.gameObject);
            letter?.Dispose();
            hud?.Dispose();
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            title ??= new GUIStyle { font = lettering, alignment = TextAnchor.MiddleCenter };
            text ??= new GUIStyle { font = lettering, alignment = TextAnchor.MiddleCenter };
            float w = Screen.width, h = Screen.height;
            title.fontSize = Mathf.Max(24, Mathf.RoundToInt(h * 0.042f));
            text.fontSize = Mathf.Max(15, Mathf.RoundToInt(h * 0.027f));
            void Caption(float y, string caption, GUIStyle style, float alpha)
            {
                Rect area = new Rect(0, h*y - style.fontSize, w, style.fontSize*2);
                style.normal.textColor = new Color(0,0,0,alpha);
                GUI.Label(area, caption, style);
                area.y -= 2;
                style.normal.textColor = new Color(1f,0.91f,0.73f,alpha);
                GUI.Label(area, caption, style);
            }
            float age = Time.time - startTime;

            if(menu==null || menu.Draw()) return;
            if (library.Inspecting)
            {
                library.DrawSlip(w, h);
            }
            else if (signal.Reading)
            {
                letter.Draw(w, h);
            }
            else
            {
                // Let the door shadow pass over him without taking control of his walk.
                float shade = Mathf.Max(signal.Arrival,rounds.Darkness);
                if (!Answered && signal.NextRoomEmpty)
                {
                    float z = transform.position.z - room.transform.position.z;
                    shade = Mathf.SmoothStep(1, 0, Mathf.Min(z, length - z) / 1.05f);
                }
                shade = Mathf.Max(shade, Mathf.Max(promise.Darkness,Mathf.Max(library.Darkness,stacks.Shade)) * 2.1f);
                if (shade > 0)
                {
                    GUI.color = new Color(.018f, .027f, .041f, shade * .48f);
                    GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                bool inStacks = Answered && transform.position.z >= room.transform.position.z + length;
                bool beyond = PastArchive || inStacks && stacks.Stage != ClosedStacks.Passage.Shut && transform.position.z > library.end.position.z;
                bool seeking = signal.Stage == PaperSignal.Chapter.Sealed;
                string line = beyond ? promise.Thought ?? library.shift.Thought ?? library.rules.Thought ?? stacks.Thought : inStacks ? library.Memory :
                    seeking ? keepsakes.Thought ?? signal.Thought : signal.Thought;
                if (beyond && balance.Message != null) letter.DrawScrap(w,h);
                else if (line != null) Caption(.13f, line, text, 1);
                string instruction = beyond ? promise.Prompt ?? library.shift.Prompt ?? balance.Prompt ?? copyRoom.Prompt ?? library.routes.Prompt ?? library.rules.Prompt ?? stacks.Prompt
                    : inStacks ? library.routes.Prompt ?? library.Prompt
                    : contact.Prompt ?? signal.Prompt ?? (seeking ? keepsakes.Prompt : null) ?? rounds.Prompt ?? signal.Hint();
                if (inStacks && library.routes.Prompt != null && library.Watchman.CanToss)
                    instruction += "       F    Toss a marble";
                Vector3? point = beyond ? promise.Point ?? library.shift.Point ?? balance.PromptPoint ?? library.routes.PromptPoint ?? library.rules.Point :
                    inStacks ? library.routes.PromptPoint ?? library.PromptPoint :
                    contact.Prompt != null ? contact.PromptPoint :
                    signal.Prompt != null ? signal.PromptPoint : seeking ? keepsakes.PromptPoint : null;
                if (age < 7 && seeking && instruction == null && line == null)
                {
                    Caption(0.12f, "R O L L   C A L L", title, Mathf.Clamp01(4 - age));
                    Caption(0.91f, orbit.SideView ? "A/D   Walk     W/S   Depth     Shift   Run     C   Crouch     Q   Look back     Tab   Camera" : "WASD   Walk     Shift   Run     C   Crouch     Q   Look back     Click   Look     Tab   Camera", text, Mathf.Clamp01(7 - age));
                }
                else
                {
                    hud.Draw(this,signal,contact.Busy ? null : instruction,point);
                }
            }
        }
    }
}
