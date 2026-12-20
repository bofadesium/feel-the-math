using UnityEngine;
using UnityEngine.XR;

namespace SunnyBackyard
{
    /// <summary>
    /// Marks a controller/ray device and mirrors its tracked pose onto the GameObject. The XR
    /// direct/ray interactors on this object then use that transform for their overlap/raycasts.
    /// </summary>
    public sealed class ControllerHand : MonoBehaviour
    {
        public XRNode Node = XRNode.RightHand;
        public string HandName = "right";

        private Transform _trackingSpace;

        private void Awake()
        {
            _trackingSpace = transform.parent != null ? transform.parent : transform;
        }

        private void LateUpdate()
        {
            var device = InputDevices.GetDeviceAtXRNode(Node);
            if (!device.isValid) return;

            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out var position) &&
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out var rotation))
            {
                transform.SetPositionAndRotation(
                    _trackingSpace.TransformPoint(position),
                    _trackingSpace.rotation * rotation);
            }
        }
    }
}