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
        public Font lettering;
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
        AudioSource sounds;
        public AudioClip[] escapement;
        AudioSource clockSound;
        int clockBeat;
        System.Random mechanism;
        Vector3 spawn;
        float startTime, finishTime, clockTime;
        bool heardClock, emptyNeighbours;
        GUIStyle title, text;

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
            letter = new FoldedLetter(lettering);
            orbit.Initialize(view);
            spawn = transform.position;
            before = Instantiate(room, room.transform.position - length * Vector3.forward, room.transform.rotation);
            after = Instantiate(room, room.transform.position + length * Vector3.forward, room.transform.rotation);
            clockSound = new GameObject("Escapement").AddComponent<AudioSource>();
            clockSound.transform.SetParent(room.transform);
            clockSound.playOnAwake = false;
            clockSound.spatialBlend = 1;
            clockSound.dopplerLevel = 0;
            clockSound.minDistance = 18f;
            clockSound.outputAudioMixerGroup = sounds.outputAudioMixerGroup;
            ResetRun();
            SetView();
        }

        void SetView()
        {
            room.SetSideView(orbit.SideView);
            before.SetSideView(orbit.SideView);
            after.SetSideView(orbit.SideView);
        }

        void ResetRun()
        {
            Pass = 0;
            Answered = Finished = false;
            heardClock = emptyNeighbours = false;
            sounds.Stop();
            signal.Restart();
            if (contact) contact.ResetProps();
            movement.ResetPose();
            orbit.ResetView();
            clockTime = 0;
            clockSound.Stop();
            clockBeat = 0;
            mechanism = new System.Random(21);
            startTime = Time.time;
            MoveOrigin(spawn);
        }

        void MoveOrigin(Vector3 position)
        {
            // Update both neighbours before rendering. Preserve any overshoot and camera orbit.
            motor.enabled = false;
            transform.position = position;
            motor.enabled = true;
            ShowRoom();
            Physics.SyncTransforms();
        }

        void ShowRoom()
        {
            int current = signal.Room;
            before.Show(current, false);
            room.Show(current, Answered);
            after.Show(current, false);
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
            if (keys != null && keys.rKey.wasPressedThisFrame) ResetRun();
            if (Finished) return;
            float dt = Time.deltaTime;
            signal.Tick(dt);
            AdvanceClock(dt);
            // Make the far side of either doorway empty before it can enter the frame.
            if (!emptyNeighbours && signal.NextRoomEmpty)
            {
                before.Show(2, false);
                after.Show(2, false);
                emptyNeighbours = true;
            }
            if (signal.HandleNote(keys))
            {
                return;
            }
            bool previous = orbit.SideView;
            orbit.ReadOrbit(dt);
            if (previous != orbit.SideView) SetView();
            Vector2 input = keys == null ? Vector2.zero :
                new Vector2(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                            keys.wKey.ReadValue() - keys.sKey.ReadValue());
            gait.focus = signal.Room == 2 && !Answered ? room.theoBed : null;
            bool crouch = keys != null && (keys.cKey.isPressed || keys.leftCtrlKey.isPressed);
            bool acting = contact.Tick(keys, dt);
            if (!acting && !crouch && movement.CrouchAmount == 0) acting = signal.TryBed(keys);
            if (!Answered && signal.Answered)
            {
                Answered = true;
                ShowRoom();
            }
            if (Answered) room.Daybreak(signal.Daylight);
            if (acting)
            {
                return;
            }
            if (keys != null && keys.qKey.wasPressedThisFrame)
                gait.CheckShoulder(Vector3.Dot(theo.transform.right, view.transform.position - transform.position));
            movement.Step(input, keys != null && keys.leftShiftKey.isPressed, orbit.Yaw, dt, crouch);

            Vector3 pos = transform.position;
            float localZ = pos.z - room.transform.position.z;
            if (localZ >= length || localZ < 0f)
            {
                int direction = localZ >= length ? 1 : -1;
                if (Answered && direction == 1)
                {
                    Finished = true;
                    finishTime = Time.time;
                    Cursor.lockState = CursorLockMode.None;
                    return;
                }
                Pass += direction;
                signal.CrossThreshold();
                MoveOrigin(pos - Vector3.forward * (length * direction));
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
            if (!Finished && !signal.Reading && orbit && movement) orbit.Follow(movement, Time.deltaTime,
                signal.ListenWeight, signal.LookForFriend, contact.AnswerFocus);
            if (contact && contact.enabled) contact.UpdateVisibility(view, Time.deltaTime);
        }

        void OnDestroy()
        {
            if (clockSound) Destroy(clockSound.gameObject);
            letter?.Dispose();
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

            if (Finished)
            {
                float fade = Mathf.Clamp01(Time.time - finishTime);
                GUI.color = new Color(0.03f,0.038f,0.05f,fade);
                GUI.DrawTexture(new Rect(0,0,w,h), Texture2D.whiteTexture);
                GUI.color = Color.white;
                float since = Time.time - finishTime;
                Caption(.46f, "“We’ll answer together.”", title, Mathf.SmoothStep(0, 1, (since - .92f) / 1.2f));
                Caption(.61f, "R    Play again", text, Mathf.Clamp01(since - 3.4f));
            }
            else if (signal.Reading)
            {
                letter.Draw(w, h);
            }
            else
            {
                // Let the door shadow pass over him without taking control of his walk.
                float shade = signal.Arrival;
                if (signal.NextRoomEmpty)
                {
                    float z = transform.position.z - room.transform.position.z;
                    shade = Mathf.SmoothStep(1, 0, Mathf.Min(z, length - z) / 1.05f);
                }
                if (shade > 0)
                {
                    GUI.color = new Color(.018f, .027f, .041f, shade * .48f);
                    GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                string line = signal.Thought;
                if (line != null) Caption(.13f, line, text, 1);
                string instruction = contact.Prompt ?? signal.Prompt ?? signal.Hint();
                if (!string.IsNullOrEmpty(instruction))
                    Caption(.89f, instruction, text, 1);
                if (age < 7 && signal.Stage == PaperSignal.Chapter.Sealed && instruction == null && line == null)
                {
                    Caption(0.12f, "R O L L   C A L L", title, Mathf.Clamp01(4 - age));
                    Caption(0.91f, orbit.SideView ? "A/D   Walk     W/S   Depth     Shift   Run     C   Crouch     Q   Look back     Tab   Camera" : "WASD   Walk     Shift   Run     C   Crouch     Q   Look back     Click   Look     Tab   Camera", text, Mathf.Clamp01(7 - age));
                }
            }
        }
    }
}