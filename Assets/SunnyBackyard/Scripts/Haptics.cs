using UnityEngine;
using UnityEngine.XR;

namespace SunnyBackyard
{
    /// <summary>
    /// Sends one short haptic pulse to the active controller and logs the full event payload.
    /// Unsupported hardware is logged as haptic_unavailable and is not a functional failure.
    /// </summary>
    public static class Haptics
    {
        public static void Pulse(XRNode node, string hand, float amplitude, float duration,
            string eventType, string itemId, string binId)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid)
            {
                Debug.Log($"[Haptic] t={Time.unscaledTime:F2} unavailable hand={hand} type={eventType} item={itemId} bin={binId} reason=no_device");
                return;
            }

            var sent = false;
            if (device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse)
            {
                device.SendHapticImpulse(0, amplitude, duration);
                sent = true;
            }

            Debug.Log(sent
                ? $"[Haptic] t={Time.unscaledTime:F2} hand={hand} type={eventType} amplitude={amplitude:F2} duration={duration:F2} item={itemId} bin={binId} status=sent"
                : $"[Haptic] t={Time.unscaledTime:F2} unavailable hand={hand} type={eventType} item={itemId} bin={binId} reason=unsupported_haptic_api");
        }
    }
}