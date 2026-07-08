using System.Collections;
using System.Linq;
using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Attaches a UI element to the wrist – automatically switches between
    /// hand tracking and controller tracking depending on what is currently in use.
    /// </summary>
    public class WristAttachment : MonoBehaviour
    {
        private enum TrackingMode { HandTracking, Controller }

        [Header("Hand Tracking")]
        [SerializeField] private OVRSkeleton skeleton;
        [SerializeField] private OVRHand hand;
        [SerializeField] private OVRSkeleton.BoneId wristBone = OVRSkeleton.BoneId.XRHand_Wrist;

        [Header("Controller Tracking")]
        [Tooltip("Which OVR controller to use for pose tracking (e.g. LTouch for left hand)")]
        [SerializeField] private OVRInput.Controller controller = OVRInput.Controller.LTouch;
        [Tooltip("Which hand side to check for controller-in-hand detection")]
        [SerializeField] private OVRInput.Hand controllerHand = OVRInput.Hand.HandLeft;
        [SerializeField] private Transform controllerAnchor;

        [Header("Offset Settings")]
        [SerializeField] private Vector3 positionOffset = new(0f, 0.05f, 0f);
        [SerializeField] private Vector3 rotationOffset = new(0f, 0f, 90f);

        [Header("Controller Offsets (override if needed)")]
        [SerializeField] private bool useControllerOffsets = false;
        [SerializeField] private Vector3 controllerPositionOffset = new(0f, 0.05f, 0f);
        [SerializeField] private Vector3 controllerRotationOffset = new(0f, 0f, 90f);

        private Transform wristTransform;
        private CanvasGroup canvasGroup;
        private TrackingMode currentMode = TrackingMode.HandTracking;
        private Transform trackingSpace;

        private void Start()
        {
            canvasGroup = GetComponentInChildren<CanvasGroup>();
            FindWristBone();

            var ovrCamera = FindAnyObjectByType<OVRCameraRig>();
            if (ovrCamera != null)
                trackingSpace = ovrCamera.trackingSpace;
        }

        private void Update()
        {
            DetectTrackingMode();

            if (currentMode == TrackingMode.HandTracking)
            {
                if (!skeleton.IsDataValid) return;
                FindWristBone();
                AttachToWristBone();
            }
            else
            {
                AttachToController();
            }
        }

        /// <summary>
        /// Detects whether hand tracking or a controller is currently active
        /// and updates <see cref="currentMode"/> accordingly.
        /// Hand tracking is preferred when the hand is tracked and no controller is held.
        /// </summary>
        private void DetectTrackingMode()
        {
            bool controllerInHand =
                OVRInput.GetControllerIsInHandState(controllerHand) ==
                OVRInput.ControllerInHandState.ControllerInHand;

            bool handIsTracked = hand != null && hand.IsTracked;

            TrackingMode newMode = (handIsTracked && !controllerInHand)
                ? TrackingMode.HandTracking
                : TrackingMode.Controller;

            if (newMode != currentMode)
            {
                currentMode = newMode;
                Debug.Log($"[WristAttachment] Switched to: {currentMode}");
            }
        }

        private void FindWristBone()
        {
            wristTransform = (from bone in skeleton.Bones
                where bone.Id == wristBone
                select bone.Transform).FirstOrDefault();
        }

        /// <summary>
        /// Positions the UI relative to the tracked wrist bone (hand tracking mode).
        /// </summary>
        private void AttachToWristBone()
        {
            if (wristTransform == null) return;

            transform.position = wristTransform.position +
                                 wristTransform.TransformDirection(positionOffset);
            transform.rotation = wristTransform.rotation *
                                 Quaternion.Euler(rotationOffset);
        }

        /// <summary>
        /// Positions the UI relative to the controller anchor (controller mode).
        /// Falls back to OVRInput pose if no anchor Transform is assigned.
        /// </summary>
        private void AttachToController()
        {
            Vector3 pos;
            Quaternion rot;

            if (controllerAnchor != null)
            {
                pos = controllerAnchor.position;
                rot = controllerAnchor.rotation;
            }
            else
            {
                pos = OVRInput.GetLocalControllerPosition(controller);
                rot = OVRInput.GetLocalControllerRotation(controller);

                if (trackingSpace != null)
                {
                    pos = trackingSpace.TransformPoint(pos);
                    rot = trackingSpace.rotation * rot;
                }
            }

            var activePos = useControllerOffsets ? controllerPositionOffset : positionOffset;
            var activeRot = useControllerOffsets ? controllerRotationOffset : rotationOffset;

            transform.position = pos + rot * activePos;
            transform.rotation = rot * Quaternion.Euler(activeRot);
        }

        private IEnumerator FadeMenu(bool show)
        {
            const float duration = 0.3f;
            var elapsed = 0f;
            var startAlpha = canvasGroup.alpha;
            var targetAlpha = show ? 1f : 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
            canvasGroup.interactable = show;
            canvasGroup.blocksRaycasts = show;
        }
    }
}