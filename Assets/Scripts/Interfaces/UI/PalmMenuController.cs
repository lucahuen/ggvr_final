using System.Linq;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Steuert Anzeige und Positionierung des Palm-Menüs.
    /// Lauscht auf PalmMenuDetector-Events und folgt der Hand.
    /// </summary>
    public class PalmMenuController : MonoBehaviour
    {
        [Header("Referenzen")] public PalmMenuDetector detectorRight;
        public OVRSkeleton skeletonRight;
        public PalmMenuDetector detectorLeft;
        public OVRSkeleton skeletonLeft;
        public GameObject menuRoot;
        public Transform centerEyeAnchor;

        [Header("Offset von der Handfläche")] public Vector3 localOffset = new Vector3(0f, 0.05f, 0f);
        public float followSpeed = 12f;

        private bool _menuVisible;
        private PalmMenuDetector _palmMenuDetector;
        private OVRSkeleton _skeleton;
        private bool _isLookingAtCamera;

        private void Awake()
        {
            _palmMenuDetector = detectorRight;
            _skeleton = skeletonRight;
        }

        public void SetMenuHand(float rightHand)
        {
            if (_palmMenuDetector != null)
                _palmMenuDetector.OnPalmStateChanged -= HandlePalmState;

            if (Mathf.Approximately(rightHand, 1))
            {
                _palmMenuDetector = detectorRight;
                _skeleton = skeletonRight;
            }
            else
            {
                _palmMenuDetector = detectorLeft;
                _skeleton = skeletonLeft;
            }

            if (isActiveAndEnabled && _palmMenuDetector != null)
                _palmMenuDetector.OnPalmStateChanged += HandlePalmState;

            _menuVisible = false;
            if (menuRoot != null)
                menuRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (_palmMenuDetector != null)
                _palmMenuDetector.OnPalmStateChanged += HandlePalmState;
        }

        private void OnDisable()
        {
            if (_palmMenuDetector != null)
                _palmMenuDetector.OnPalmStateChanged -= HandlePalmState;
        }

        private void HandlePalmState(bool visible)
        {
            _menuVisible = visible;
            menuRoot.SetActive(visible);
        }

        private void LateUpdate()
        {
            if (!_menuVisible || !_skeleton.IsDataValid) return;

            var wrist = GetWristTransform();
            if (!wrist) return;

            var targetPos = wrist.TransformPoint(localOffset);
            Quaternion targetRot;

            if (_isLookingAtCamera)
            {
                var lookDirection = targetPos - centerEyeAnchor.position;

                if (lookDirection.sqrMagnitude < 0.0001f) return;

                targetRot = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
            }
            else
            {
                // Handflächennormale als Blickrichtung des Canvas
                var palmNormal = wrist.up;

                // Oberkante immer waagrecht: World-Up als festen Up-Vektor erzwingen
                var upVec = Vector3.up;
                if (Mathf.Abs(Vector3.Dot(palmNormal, Vector3.up)) > 0.95f)
                {
                    upVec = wrist.up; // Fallback wenn Hand fast waagrecht auf Kopfhöhe
                }

                targetRot = Quaternion.LookRotation(palmNormal, upVec);
            }


            menuRoot.transform.position = Vector3.Lerp(
                menuRoot.transform.position, targetPos, Time.deltaTime * followSpeed);
            menuRoot.transform.rotation = Quaternion.Slerp(
                menuRoot.transform.rotation, targetRot, Time.deltaTime * followSpeed);
        }

        private Transform GetWristTransform()
        {
            return (from bone in _skeleton.Bones
                where bone.Id == OVRSkeleton.BoneId.XRHand_Palm
                select bone.Transform).FirstOrDefault();
        }

        public void SetIsLookingAtCamera(bool isLookingAtCamera)
        {
            _isLookingAtCamera = isLookingAtCamera;
        }
    }
}