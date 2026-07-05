using System.Collections;
using System.Linq;
using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Represents an attachment point for objects or components on a wrist-related interface in Unity.
    /// This class can be used to manage, anchor, or interact with elements associated with the wrist in a UI or gameplay context.
    /// </summary>
    public class WristAttachment : MonoBehaviour
    {
        [Header("Hand Tracking")] [SerializeField]
        private OVRSkeleton skeleton;

        [SerializeField] private OVRHand hand;
        [SerializeField] private OVRSkeleton.BoneId wristBone = OVRSkeleton.BoneId.XRHand_End;

        [Header("Offset Settings")] [SerializeField]
        private Vector3 positionOffset = new(0f, 0.05f, 0f);

        [SerializeField] private Vector3 rotationOffset = new(0f, 0f, 90f);
        [SerializeField] private bool followLeftHand = true;

        private Transform wristTransform;
        private CanvasGroup canvasGroup;
        private bool isVisible = false;

        
        /// <summary>
        /// Initializes the WristAttachment by finding the CanvasGroup component and finding the wrist bone transform.
        /// </summary>
        private void Start()
        {
            canvasGroup = GetComponentInChildren<CanvasGroup>();
            FindWristBone();
        }

        /// <summary>
        /// Finds the wrist bone's transform within the OVRSkeleton based on the specified bone ID.
        /// This method queries the skeleton's list of bones to locate the bone that matches the configured wristBone ID
        /// and assigns its Transform to the wristTransform field. If no match is found, wristTransform is set to null.
        /// </summary>
        private void FindWristBone()
        {
            wristTransform = (from bone in skeleton.Bones
                where bone.Id == wristBone
                select bone.Transform).FirstOrDefault();
        }

        /// <summary>
        /// Updates the attachment of the GameObject to the wrist bone by validating the skeleton data,
        /// finding the wrist bone transform, and invoking the attachment logic.
        /// This method ensures that the GameObject maintains its position and rotation relative to the wrist
        /// while adhering to the configured offsets and tracking settings.
        /// </summary>
        private void Update()
        {
            if (!skeleton.IsDataValid) return;
            FindWristBone();
            AttachToWrist();
        }

        /// <summary>
        /// Attaches the current GameObject to the wrist bone specified in the skeleton.
        /// This method adjusts the position and rotation of the GameObject based on the wrist bone's
        /// transform, applying the specified position and rotation offsets.
        /// The attachment only occurs if the followLeftHand flag is enabled and the wristTransform
        /// has been successfully determined.
        /// </summary>
        private void AttachToWrist()
        {
            if (!followLeftHand) return;
            if (wristTransform == null) return;

            // Position am Handgelenk
            transform.position = wristTransform.position +
                                 wristTransform.TransformDirection(positionOffset);

            // Rotation anpassen
            transform.rotation = wristTransform.rotation *
                                 Quaternion.Euler(rotationOffset);

        }

        /// <summary>
        /// Gradually fades the menu's visibility by interpolating the alpha of the CanvasGroup
        /// over a specified duration. This method adjusts the CanvasGroup's alpha, interactable,
        /// and blocksRaycasts properties based on the specified show parameter.
        /// </summary>
        /// <param name="show">A boolean indicating whether to fade the menu in (true) or out (false).</param>
        /// <returns>An IEnumerator used to control the fade process over multiple frames.</returns>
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