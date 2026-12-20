using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLiving.VR
{
    // Tracks headset and controller poses, with an OpenXR hand aim pose when available.
    public sealed class TrackedDevicePose : MonoBehaviour
    {
        public enum Device { Head, Left, Right }
        [SerializeField] private Device device;
        private InputAction position, rotation, handPosition, handRotation, handTracked;
        public void Configure(Device value)
        {
            if (device == value) return;
            bool active = Application.isPlaying && isActiveAndEnabled;
            if (active) OnDisable();
            device = value;
            if (active) OnEnable();
        }
        private void OnEnable()
        {
            string layout = device == Device.Head ? "<XRHMD>" : device == Device.Left ? "<XRController>{LeftHand}" : "<XRController>{RightHand}";
            position = new InputAction("Tracked position", InputActionType.Value, layout + "/devicePosition");
            rotation = new InputAction("Tracked rotation", InputActionType.Value, layout + "/deviceRotation");
            position.Enable(); rotation.Enable();
            if (device != Device.Head)
            {
                string hand = device == Device.Left ? "<HandInteraction>{LeftHand}" : "<HandInteraction>{RightHand}";
                handPosition = new InputAction("Hand aim position", InputActionType.Value, hand + "/pointerPosition");
                handRotation = new InputAction("Hand aim rotation", InputActionType.Value, hand + "/pointerRotation");
                handTracked = new InputAction("Hand tracking", InputActionType.Button, hand + "/isTracked");
                handPosition.Enable(); handRotation.Enable(); handTracked.Enable();
            }
            Application.onBeforeRender += ApplyPose;
        }
        private void Update() { ApplyPose(); }
        private void ApplyPose()
        {
            if (handTracked != null && handTracked.IsPressed() && handPosition.controls.Count > 0 && handRotation.controls.Count > 0)
            {
                transform.localPosition = handPosition.ReadValue<Vector3>();
                transform.localRotation = handRotation.ReadValue<Quaternion>();
                return;
            }
            if (position != null && position.controls.Count > 0) transform.localPosition = position.ReadValue<Vector3>();
            if (rotation != null && rotation.controls.Count > 0) transform.localRotation = rotation.ReadValue<Quaternion>();
        }
        private void OnDisable()
        {
            Application.onBeforeRender -= ApplyPose;
            position?.Dispose(); rotation?.Dispose(); handPosition?.Dispose(); handRotation?.Dispose(); handTracked?.Dispose();
            position = null; rotation = null; handPosition = null; handRotation = null; handTracked = null;
        }
    }
}