using UnityEngine;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeelTheMath.Core
{
    /// <summary>
    /// One small input surface for every lesson: a pointer ray, a trigger, Next / Back, a stick and a wrist twist.
    /// Reads PICO controllers through Unity XR input devices; in the PICO Emulator the PC's mouse and keys drive a
    /// controller too. Falls back to mouse + keyboard (Editor) and finally to head gaze, so every lesson can be
    /// finished with any of them.
    /// </summary>
    public sealed class PlayerInput : MonoBehaviour
    {
        public enum Source { Controller, Mouse, Gaze }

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
        /// <summary>Change of wrist roll this frame, degrees (Q / E on a keyboard).</summary>
        public float RollDelta { get; private set; }

        /// <summary>The keyboard (Q / E) part of <see cref="RollDelta"/>, degrees this frame.</summary>
        public float KeyRollDelta { get; private set; }
        /// <summary>Change of pointer yaw this frame, degrees.</summary>
        public float YawDelta { get; private set; }

        /// <summary>Set by the UI when the trigger press landed on a button, so lessons ignore it.</summary>
        public bool TriggerConsumed { get; set; }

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
        private Transform _controllerVisual;

        public void Init(Transform head, Material rayMaterial, Material controllerMaterial, Material dotMaterial)
        {
            Head = head;
            TrackingSpace = head.parent != null ? head.parent : head;
            Rig = TrackingSpace.parent != null ? TrackingSpace.parent : TrackingSpace;

            var rayGo = new GameObject("PointerRay");
            rayGo.transform.SetParent(transform, false);
            _ray = rayGo.AddComponent<LineRenderer>();
            _ray.positionCount = 2;
            _ray.widthMultiplier = 0.004f;
            _ray.sharedMaterial = rayMaterial;
            _ray.numCapVertices = 2;

            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "PointerDot";
            Destroy(dot.GetComponent<Collider>());
            dot.transform.SetParent(transform, false);
            dot.GetComponent<Renderer>().sharedMaterial = dotMaterial;
            _dot = dot.transform;

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vis.name = "ControllerVisual";
            Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(transform, false);
            vis.transform.localScale = new Vector3(0.035f, 0.025f, 0.12f);
            vis.GetComponent<Renderer>().sharedMaterial = controllerMaterial;
            _controllerVisual = vis.transform;
        }

        private void Update()
        {
            if (Head == null) return;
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

            PointerRay = ray;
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
            }
            else if (kb != null)
            {
                NextDown |= kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.nKey.wasPressedThisFrame;
                BackDown |= kb.backspaceKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame;
                TriggerDown |= kb.tKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame;
            }
#endif
            Stick = Vector2.ClampMagnitude(stick, 1f);

            float roll = pose.rotation.eulerAngles.z;
            float yaw = Quaternion.LookRotation(ray.direction).eulerAngles.y;
            KeyRollDelta = keyRoll;
            RollDelta = (haveController && _hasPrevRoll ? Mathf.DeltaAngle(_prevRoll, roll) : 0f) + keyRoll;
            YawDelta = _hasPrevRoll ? Mathf.DeltaAngle(_prevYaw, yaw) : 0f;
            _prevRoll = roll; _prevYaw = yaw; _hasPrevRoll = true;

            Walk(moveStick);
            UpdateVisuals(haveController);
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
            Vector3 fwd = Vector3.ProjectOnPlane(Head.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Rig.position += (fwd * move.y + right * move.x) * (moveSpeed * Time.deltaTime);
            KeepInPlayArea();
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
            // Looking along your own gaze, a ray is seen end-on and covers what you point at: gaze gets only the dot.
            _ray.enabled = PointerSource == Source.Controller;
            _dot.gameObject.SetActive(show);
            _controllerVisual.gameObject.SetActive(haveController);
            if (haveController)
            {
                _controllerVisual.SetPositionAndRotation(PointerPose.position, PointerPose.rotation);
            }
            Vector3 start = PointerRay.origin + PointerRay.direction * 0.1f;
            float len = Physics.Raycast(PointerRay, out RaycastHit hit, 10f) ? hit.distance : 3f;
            _ray.SetPosition(0, start);
            _ray.SetPosition(1, PointerRay.origin + PointerRay.direction * len);
            _ray.widthMultiplier = TriggerHeld ? 0.005f : 0.003f;

            // About half a degree wide at any distance; it shrinks while the trigger is held.
            _dot.position = PointerRay.origin + PointerRay.direction * len;
            _dot.localScale = Vector3.one * (Vector3.Distance(Head.position, _dot.position) * (TriggerHeld ? 0.006f : 0.009f));
        }

        /// <summary>Where the pointer ray crosses a plane, if it does in front of the pointer.</summary>
        public bool RaycastPlane(Plane plane, out Vector3 point)
        {
            point = default;
            if (!plane.Raycast(PointerRay, out float d) || d < 0) return false;
            point = PointerRay.GetPoint(d);
            return true;
        }
    }
}
