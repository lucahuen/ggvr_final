using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Erkennt, ob die Handfläche zur Kamera zeigt ("Palm-Up"-Geste).
    /// Liest Daten direkt aus OVRSkeleton.
    /// </summary>
    [RequireComponent(typeof(OVRSkeleton))]
    public class PalmMenuDetector : MonoBehaviour
    {
        [Header("Einstellungen")]
        [Tooltip("Winkel-Schwelle in Grad (0 = exakt zur Kamera, 90 = senkrecht)")]
        [Range(0f, 90f)]
        public float activationAngle = 45f;

        [Tooltip("Minimale Zeit in Sekunden, die die Geste gehalten werden muss")]
        public float dwellTime = 0.3f;

        private bool IsPalmFacingCamera { get; set; }

        private OVRSkeleton _skeleton;
        private Camera _camera;
        private float _dwellTimer;

        // Event: andere Komponenten können sich registrieren
        public Action<bool> OnPalmStateChanged;

        private void Awake()
        {
            _skeleton = GetComponent<OVRSkeleton>();
            _camera = Camera.main;
        }

        private void Update()
        {
            if (!_skeleton.IsInitialized || !_skeleton.IsDataValid)
                return;

            // Handflächennormale aus dem Wrist-Knochen holen
            var palmNormal = GetPalmNormal();

            // Vektor vom Handgelenk zur Kamera
            var toCam = (_camera.transform.position - transform.position).normalized;

            // Dot-Product: 1 = zeigt direkt zur Kamera, -1 = zeigt weg
            var dot = Vector3.Dot(palmNormal, toCam);
            var angle = Mathf.Acos(Mathf.Clamp(dot, -1f, 1f)) * Mathf.Rad2Deg;

            var palmVisible = angle < activationAngle;

            // Dwell-Timer: verhindert Flackern durch kurze Unterbrechungen
            if (palmVisible)
            {
                _dwellTimer += Time.deltaTime;
            }
            else
            {
                _dwellTimer = 0f;
            }

            var newState = _dwellTimer >= dwellTime;

            if (newState == IsPalmFacingCamera) return;
            IsPalmFacingCamera = newState;
            OnPalmStateChanged?.Invoke(IsPalmFacingCamera);
        }

        private Vector3 GetPalmNormal()
        {
            // Knochen-Dictionary für schnellen Zugriff aufbauen
            var bones = _skeleton.Bones;
            foreach (var bone in bones)
            {
                if (bone.Id == OVRSkeleton.BoneId.XRHand_Palm)
                {
                    // Die lokale Y-Achse des Handgelenks entspricht der Handflächennormale
                    // (abhängig vom Skeleton-Typ; ggf. -up oder forward testen)
                    return -bone.Transform.up;
                }
            }

            return -transform.up; // Fallback
        }
    }
}