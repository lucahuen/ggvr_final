using System.Collections;
using System.Linq;
using UnityEngine;

namespace Interfaces.UI
{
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

        private void Start()
        {
            canvasGroup = GetComponentInChildren<CanvasGroup>();
            FindWristBone();
        }

        private void FindWristBone()
        {
            wristTransform = (from bone in skeleton.Bones
                where bone.Id == wristBone
                select bone.Transform).FirstOrDefault();
        }

        private void Update()
        {
            if (!skeleton.IsDataValid) return;
            FindWristBone();
            AttachToWrist();
        }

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