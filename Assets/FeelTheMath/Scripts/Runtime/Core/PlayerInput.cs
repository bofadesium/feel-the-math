using UnityEngine;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeelTheMath.Core
{
    /// <summary>
    /// One small input surface for every lesson: a piece of chalk to point with, a trigger, Next / Back, a stick and a wrist twist.
    /// Reads PICO controllers through Unity XR input devices; in the PICO Emulator the PC's mouse and keys drive a
    /// controller too. Falls back to mouse + keyboard (Editor) and finally to head gaze, so every lesson can be
    /// finished with any of them. On a phone (<see cref="PhoneView"/>) a finger is the pointer and the trigger. It runs
    /// before the scripts that use it.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerInput : MonoBehaviour
    {
        public enum Source { Controller, Mouse, Gaze, Touch }

        [Tooltip("Metres per second for stick / WASD walking.")]
        public float moveSpeed = 1.2f;

        public Transform Head { get; private set; }
        public Transform TrackingSpace { get; private set; }
        public Transform Rig { get; private set; }

        public Source PointerSource { get; private set; } = Source.Gaze;
        public Ray PointerRay { get; private set; }
        /// <summary>Controller pose in world space (or the pointer origin when no controller).</summary>
        public Pose PointerPose { get; private set; }

        public bool TriggerHeld { get; private set; }
        public bool TriggerDown { get; private set; }
        public bool TriggerUp { get; private set; }
        public bool NextDown { get; private set; }
        public bool BackDown { get; private set; }
        /// <summary>Right stick (or arrow keys), each axis in [-1, 1].</summary>
        public Vector2 Stick { get; private set; }
        /// <summary>The walking stick (left stick, or WASD): steps that move the player themselves read it.</summary>
        public Vector2 Move { get; private set; }
        /// <summary>Change of wrist roll this frame, degrees (Q / E on a keyboard).</summary>
        public float RollDelta { get; private set; }

        /// <summary>The keyboard (Q / E) part of <see cref="RollDelta"/>, degrees this frame.</summary>
        public float KeyRollDelta { get; private set; }
        /// <summary>Change of pointer yaw this frame, degrees.</summary>
        public float YawDelta { get; private set; }

        /// <summary>Set by the UI when the trigger press landed on a button, so lessons ignore it.</summary>
        public bool TriggerConsumed { get; set; }

        /// <summary>
        /// The moment to do what a press on the board is for, in a step where pointing means something, too. A controller does
        /// it as the trigger is pulled. A finger can only point by touching, so it is done as a short touch ends.
        /// </summary>
        public bool Clicked { get; private set; }
        /// <summary>As <see cref="Clicked"/>, but a finger may have moved first: aim, then let go.</summary>
        public bool LetGo { get; private set; }

        /// <summary>The phone's screen, or null in the headset.</summary>
        public PhoneView Phone { get; set; }
        /// <summary>The ray that buttons go by: the pointer, or a finger in the phone's side column.</summary>
        public Ray ButtonRay { get; private set; }
        private bool _pressTaken;

        /// <summary>
        /// True while an answer box is taking typing. Keyboard shortcuts (Space, Backspace, T, WASD...) then type
        /// instead of acting; Tab presses the button you are pointing or looking at.
        /// </summary>
        public static bool TextEntryActive { get; set; }

        private bool _prevTrigger, _prevA, _prevB;
        private float _prevRoll, _prevYaw;
        private bool _hasPrevRoll;
        private LineRenderer _ray;
        private Transform _dot;
        private Transform _controllerVisual, _chalk;

        public void Init(Transform head, Material rayMaterial, Material chalkMaterial, Material dotMaterial)
        {
            Head = head;
            TrackingSpace = head.parent != null ? head.parent : head;
            Rig = TrackingSpace.parent != null ? TrackingSpace.parent : TrackingSpace;
            if (PhoneMode.On) return;   // a finger needs no chalk and no ray

            var rayGo = new GameObject("PointerRay");
            rayGo.transform.SetParent(transform, false);
            _ray = rayGo.AddComponent<LineRenderer>();
            _ray.positionCount = 2;
            _ray.widthMultiplier = 0.004f;
            _ray.sharedMaterial = rayMaterial;
            _ray.widthCurve = AnimationCurve.Linear(0, 0.15f, 1, 1);   // thin at the hand, so it never covers the view

            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "PointerDot";
            Draw.Discard(dot.GetComponent<Collider>());
            dot.transform.SetParent(transform, false);
            dot.GetComponent<Renderer>().sharedMaterial = dotMaterial;
            _dot = dot.transform;

            _controllerVisual = Chalk("HeldChalk", chalkMaterial);
            _controllerVisual.localScale = Vector3.one * 0.09f;
            _chalk = Chalk("PointerChalk", chalkMaterial);
        }

        /// <summary>A stick of chalk 1 unit long. It lies along +z with its tip at the origin.</summary>
        private Transform Chalk(string name, Material material)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            // A long body and a short, worn tip.
            foreach (var (from, length, width) in new[] { (0.1f, 0.9f, 0.13f), (0f, 0.1f, 0.095f) })
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Draw.Discard(part.GetComponent<Collider>());
                part.transform.SetParent(root, false);
                part.transform.localPosition = new Vector3(0, 0, from + length / 2);
                part.transform.localRotation = Quaternion.Euler(90, 0, 0);
                part.transform.localScale = new Vector3(width, length / 2, width);
                var r = part.GetComponent<Renderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        private void Update()
        {
            if (Head == null) return;
            if (Phone != null) { ReadPhone(); return; }
            TriggerConsumed = false;

            bool trigger = false, a = false, b = false;
            Vector2 stick = Vector2.zero, moveStick = Vector2.zero;
            Pose pose = default;
            bool haveController = TryReadController(XRNode.RightHand, ref pose, ref trigger, ref a, ref b, ref stick)
                                  || TryReadController(XRNode.LeftHand, ref pose, ref trigger, ref a, ref b, ref stick);
            ReadStick(XRNode.LeftHand, ref moveStick);

            Ray ray;
            if (haveController)
            {
                PointerSource = Source.Controller;
                ray = new Ray(pose.position, pose.rotation * Vector3.forward);
            }
            else if (TryMouseRay(out ray))
            {
                PointerSource = Source.Mouse;
                pose = new Pose(ray.origin, Quaternion.LookRotation(ray.direction));
            }
            else
            {
                PointerSource = Source.Gaze;
                ray = new Ray(Head.position, Head.forward);
                pose = new Pose(Head.position, Head.rotation);
            }

            ReadKeyboardAndMouse(ref trigger, ref a, ref b, ref stick, ref moveStick, out float keyRoll);

            PointerRay = ButtonRay = ray;
            PointerPose = pose;
            TriggerDown = trigger && !_prevTrigger;
            TriggerUp = !trigger && _prevTrigger;
            TriggerHeld = trigger;
            NextDown = a && !_prevA;
            BackDown = b && !_prevB;
            _prevTrigger = trigger; _prevA = a; _prevB = b;
#if ENABLE_INPUT_SYSTEM
            // Short key taps (for example injected by adb) can press and release within one frame.
            var kb = Keyboard.current;
            if (kb != null && TextEntryActive)
            {
                TriggerDown |= kb.tabKey.wasPressedThisFrame;
                // Enter may end the typing. Held a little longer, it must not count as Next as well.
                _prevTrigger |= kb.tKey.isPressed || kb.fKey.isPressed;
                _prevA |= kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.numpadEnterKey.isPressed || kb.nKey.isPressed;
                _prevB |= kb.backspaceKey.isPressed || kb.bKey.isPressed;
            }
            else if (kb != null)
            {
                NextDown |= kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.nKey.wasPressedThisFrame;
                BackDown |= kb.backspaceKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame;
                TriggerDown |= kb.tKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame;
            }
#endif
            Stick = Vector2.ClampMagnitude(stick, 1f);
            Clicked = LetGo = TriggerDown;

            float roll = pose.rotation.eulerAngles.z;
            float yaw = Quaternion.LookRotation(ray.direction).eulerAngles.y;
            KeyRollDelta = keyRoll;
            RollDelta = (haveController && _hasPrevRoll ? Mathf.DeltaAngle(_prevRoll, roll) : 0f) + keyRoll;
            YawDelta = _hasPrevRoll ? Mathf.DeltaAngle(_prevYaw, yaw) : 0f;
            _prevRoll = roll; _prevYaw = yaw; _hasPrevRoll = true;

            Move = moveStick;
            if (!Riding) Walk(moveStick);
            UpdateVisuals(haveController);
        }

        /// <summary>
        /// A finger in place of everything else. The pointer stays where the last touch was, but nothing is under it once the
        /// finger is up (<see cref="RaycastPlane"/>). A touch in the side column only reaches the buttons there.
        /// </summary>
        private void ReadPhone()
        {
            _pressTaken |= TriggerConsumed;
            Phone.ReadTouches(Time.deltaTime);
            bool held = Phone.Held, side = Phone.InSide;
            PointerSource = Source.Touch;
            TriggerDown = held && !_prevTrigger;
            TriggerUp = !held && _prevTrigger;
            TriggerHeld = held;
            _prevTrigger = held;
            if (TriggerDown) _pressTaken = side;
            LetGo = Phone.Released && !_pressTaken;
            Clicked = Phone.Tapped && !_pressTaken;
            TriggerConsumed = held && side;
            if (held)
            {
                ButtonRay = Phone.Ray();
                if (!side) { PointerRay = ButtonRay; PointerPose = new Pose(ButtonRay.origin, Quaternion.LookRotation(ButtonRay.direction)); }
            }
            else if (PointerRay.direction == Vector3.zero) PointerRay = ButtonRay = new Ray(Head.position, Vector3.up);   // nothing was touched yet

            NextDown = false;
            BackDown = Phone.TakeBack();
#if ENABLE_INPUT_SYSTEM
            // Android's own Back, a swipe from the edge or a button, arrives as Escape.
            if (Keyboard.current != null) BackDown |= Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
            RollDelta = KeyRollDelta = YawDelta = 0;
            Stick = Phone.StickUse == Thumbstick.Adjust ? Phone.Stick : Vector2.zero;
            Move = Phone.StickUse == Thumbstick.Walk ? Phone.Stick : Vector2.zero;
            if (!Riding) Walk(Move);
        }

        private bool TryReadController(XRNode node, ref Pose pose, ref bool trigger, ref bool a, ref bool b, ref Vector2 stick)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid) return false;
            if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 p)) return false;
            device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion r);
            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked) return false;

            pose = new Pose(TrackingSpace.TransformPoint(p), TrackingSpace.rotation * r);
            if (device.TryGetFeatureValue(CommonUsages.triggerButton, out bool t)) trigger |= t;
            if (device.TryGetFeatureValue(CommonUsages.primaryButton, out bool pa)) a |= pa;
            if (device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool sb)) b |= sb;
            if (device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 s)) stick = s;
            return true;
        }

        private static void ReadStick(XRNode node, ref Vector2 stick)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid && device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 s)) stick = s;
        }

        private bool TryMouseRay(out Ray ray)
        {
            ray = default;
#if ENABLE_INPUT_SYSTEM
            var cam = Head.GetComponent<Camera>();
            if (Mouse.current == null || cam == null || XRSettings.isDeviceActive) return false;
            ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            return true;
#else
            return false;
#endif
        }

        private void ReadKeyboardAndMouse(ref bool trigger, ref bool a, ref bool b, ref Vector2 stick, ref Vector2 move, out float roll)
        {
            roll = 0f;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && !XRSettings.isDeviceActive) trigger |= Mouse.current.leftButton.isPressed;
            var k = Keyboard.current;
            if (k == null) return;
            if (TextEntryActive)
            {
                // Letters and Space are being typed into an answer; only Tab acts as the trigger.
                trigger |= k.tabKey.isPressed;
                return;
            }
            trigger |= k.tKey.isPressed || k.fKey.isPressed;
            a |= k.spaceKey.isPressed || k.enterKey.isPressed || k.nKey.isPressed;
            b |= k.backspaceKey.isPressed || k.bKey.isPressed;
            var arrows = new Vector2((k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0),
                                     (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0));
            if (arrows != Vector2.zero) stick = arrows;
            var wasd = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                                   (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            if (wasd != Vector2.zero) move = wasd;
            roll = ((k.qKey.isPressed ? 1 : 0) - (k.eKey.isPressed ? 1 : 0)) * 180f * Time.deltaTime;
#endif
        }

        private void Walk(Vector2 move)
        {
            if (move.sqrMagnitude < 0.04f || Rig == null) return;
            Vector3 fwd = Phone != null ? Phone.Ahead : Vector3.ProjectOnPlane(Head.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Rig.position += (fwd * move.y + right * move.x) * (moveSpeed * Time.deltaTime);
            KeepInPlayArea();
        }

        /// <summary>True from <see cref="CarryTo"/> to <see cref="BringBack"/>: the step moves the learner, so stick walking and the room's edges are off.</summary>
        public bool Riding { get; private set; }
        private Vector3 _homeFeet, _homeFacing;

        /// <summary>Takes the learner to another place (the slope ride, Graph world), standing on a spot and facing a direction.</summary>
        /// <param name="lookDown">How far down there is something to see, degrees. Only a phone's camera uses it; a head does that by itself.</param>
        public void CarryTo(Vector3 feet, Vector3 facing, float lookDown = 10)
        {
            if (!Riding)
            {
                _homeFeet = new Vector3(Head.position.x, Rig.position.y, Head.position.z);
                _homeFacing = Facing;
            }
            Riding = true;
            Stand(feet, facing);
            Phone?.Carried(lookDown);
        }

        /// <summary>Puts the learner back where they stood before the trip, facing the same way, however far they walked during it.</summary>
        public void BringBack()
        {
            if (!Riding) return;
            Riding = false;
            Stand(_homeFeet, _homeFacing);
        }

        /// <summary>Where the learner is looking, along the floor.</summary>
        private Vector3 Facing
        {
            get
            {
                Vector3 look = Vector3.ProjectOnPlane(Head.forward, Vector3.up);
                return look.sqrMagnitude > 1e-4f ? look : Vector3.ProjectOnPlane(Head.forward.y < 0 ? Head.up : -Head.up, Vector3.up);
            }
        }

        private void Stand(Vector3 feet, Vector3 facing)
        {
            Rig.RotateAround(Head.position, Vector3.up, Vector3.SignedAngle(Facing, facing, Vector3.up));
            Vector3 offset = Head.position - Rig.position;
            offset.y = 0;
            Rig.position = feet - offset;
        }

        /// <summary>The room the learner may walk in, set by the app; walking stops at its edges.</summary>
        public Transform PlayAreaSpace;
        /// <summary>Walkable rectangle in <see cref="PlayAreaSpace"/> local x / z (metres).</summary>
        public Rect PlayArea = new Rect(-2.5f, -3f, 5f, 4f);

        /// <summary>Stick and keyboard walking never takes the head through the board or off the floor.</summary>
        private void KeepInPlayArea()
        {
            if (PlayAreaSpace == null || Head == null) return;
            Vector3 local = PlayAreaSpace.InverseTransformPoint(Head.position);
            float x = Mathf.Clamp(local.x, PlayArea.xMin, PlayArea.xMax);
            float z = Mathf.Clamp(local.z, PlayArea.yMin, PlayArea.yMax);
            if (Mathf.Approximately(x, local.x) && Mathf.Approximately(z, local.z)) return;
            Vector3 target = PlayAreaSpace.TransformPoint(new Vector3(x, local.y, z));
            Vector3 shift = target - Head.position; shift.y = 0;
            Rig.position += shift;
        }

        private void UpdateVisuals(bool haveController)
        {
            if (_ray == null) return;
            bool show = PointerSource != Source.Mouse;
            // Looking along your own gaze, a ray is seen end-on and the chalk stays in the middle of the view: gaze gets only the dot.
            _ray.enabled = PointerSource == Source.Controller;
            _dot.gameObject.SetActive(show);
            _chalk.gameObject.SetActive(PointerSource == Source.Controller);
            _controllerVisual.gameObject.SetActive(haveController);
            if (haveController)
            {
                // Held like chalk: the tip is at the front.
                _controllerVisual.SetPositionAndRotation(PointerPose.position + PointerPose.rotation * new Vector3(0, 0, 0.045f), PointerPose.rotation * Quaternion.Euler(0, 180, 0));
            }
            Vector3 start = PointerRay.origin + PointerRay.direction * 0.1f;
            float len = Physics.Raycast(PointerRay, out RaycastHit hit, 20f) ? hit.distance : 3f;   // across a room-size graph
            _ray.SetPosition(0, start);
            _ray.SetPosition(1, PointerRay.origin + PointerRay.direction * len);
            _ray.widthMultiplier = TriggerHeld ? 0.004f : 0.0025f;

            // The chalk's tip touches the exact point aimed at, marked by a dot a third of a degree wide. The stick leans
            // back toward the learner's right hand, clear of what is above and left of the tip. Both keep their size on
            // screen at any distance; holding the trigger presses the chalk to the board.
            Vector3 tip = PointerRay.origin + PointerRay.direction * len;
            float far = Vector3.Distance(Head.position, tip);
            _dot.position = tip;
            _dot.localScale = Vector3.one * (far * (TriggerHeld ? 0.007f : 0.005f));
            Vector3 toEye = (Head.position - tip).normalized;
            Vector3 lean = Head.right * 0.55f - Head.up * 0.75f + toEye * (TriggerHeld ? 0.7f : 0.35f);
            lean += hit.normal * Mathf.Max(0, 0.3f - Vector3.Dot(lean, hit.normal));   // on a surface seen at a slant, lean out of it too, or the stick sinks in
            _chalk.SetPositionAndRotation(tip + toEye * (TriggerHeld ? 0f : far * 0.004f), Quaternion.LookRotation(lean, Head.up));
            _chalk.localScale = Vector3.one * (far * 0.085f);
        }

        /// <summary>Where the pointer ray crosses a plane, if it does in front of the pointer.</summary>
        public bool RaycastPlane(Plane plane, out Vector3 point)
        {
            point = default;
            if (PointerSource == Source.Touch && (!TriggerHeld || Phone.InSide)) return false;   // no finger, no pointer
            if (!plane.Raycast(PointerRay, out float d) || d < 0) return false;
            point = PointerRay.GetPoint(d);
            return true;
        }
    }
}
