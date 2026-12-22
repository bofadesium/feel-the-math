using UnityEngine;

namespace SunnyBackyard
{
    /// <summary>
    /// Keeps a root-level ray interactor aligned with its source controller. XR
    /// Interaction Toolkit allows only one interactor per GameObject and registers
    /// root-level interactors, so the right controller's ray lives on a sibling and
    /// follows the controller pose.
    /// </summary>
    public sealed class ControllerRayHand : MonoBehaviour
    {
        public Transform Source;

        private void LateUpdate()
        {
            if (Source != null)
            {
                transform.SetPositionAndRotation(Source.position, Source.rotation);
                return;
            }

            var parent = transform.parent;
            if (parent != null)
                transform.SetPositionAndRotation(parent.position, parent.rotation);
        }
    }
}
