using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Detects a horizontal swipe gesture on the wrist menu and triggers panel navigation.
    /// Attach this to the WristMenu root GameObject.
    /// </summary>
    public class WristMenuSwipeDetector : MonoBehaviour
    {
        [Header("Swipe Settings")]
        [Tooltip("Minimale horizontale Bewegung, um einen Swipe auszulösen")]
        [SerializeField] private float swipeThreshold = 0.08f;

        [Tooltip("Maximale vertikale Abweichung, damit es noch als horizontaler Swipe gilt")]
        [SerializeField] private float verticalTolerance = 0.04f;

        [Tooltip("Zeitfenster in Sekunden, in dem der Swipe erkannt wird")]
        [SerializeField] private float swipeTimeWindow = 0.4f;

        [Tooltip("Cooldown in Sekunden zwischen zwei Swipes")]
        [SerializeField] private float swipeCooldown = 0.5f;

        [Header("Tracking")]
        [Tooltip("Der getrackte Punkt (z. B. Fingerspitze), der den Swipe ausführt")]
        [SerializeField] private Transform trackedPoint;

        [Tooltip("Der Ankerpunkt des WristMenu – Swipes werden nur erkannt, wenn der trackedPoint nahe genug ist")]
        [SerializeField] private Transform menuAnchor;

        [Tooltip("Maximale Distanz in Metern zum Menü-Anker, damit ein Swipe registriert wird")]
        [SerializeField] private float anchorProximityRadius = 0.15f;

        private Vector3 swipeStartPos;
        private float swipeStartTime;
        private bool isSwiping;
        private float lastSwipeTime = -999f;

        private void Update()
        {
            if (trackedPoint == null || WristMenuManager.Instance == null) return;
            if (!WristMenuManager.Instance.IsInitialized) return;

            var currentPos = trackedPoint.position;
            var anchor = menuAnchor != null ? menuAnchor : transform;

            if (Vector3.Distance(currentPos, anchor.position) > anchorProximityRadius)
            {
                isSwiping = false;
                return;
            }

            if (!isSwiping)
            {
                swipeStartPos = currentPos;
                swipeStartTime = Time.time;
                isSwiping = true;
            }

            var elapsed = Time.time - swipeStartTime;

            if (elapsed > swipeTimeWindow)
            {
                swipeStartPos = currentPos;
                swipeStartTime = Time.time;
                return;
            }

            var delta = currentPos - swipeStartPos;
            var horizontalDelta = delta.x;
            var verticalDelta = Mathf.Abs(delta.y);

            var cooldownOk = (Time.time - lastSwipeTime) > swipeCooldown;

            if (!cooldownOk || !(verticalDelta < verticalTolerance)) return;
            if (horizontalDelta > swipeThreshold)
            {
                WristMenuManager.Instance.ShowNextPanel();
                lastSwipeTime = Time.time;
                isSwiping = false;
            }
            else if (horizontalDelta < -swipeThreshold)
            {
                WristMenuManager.Instance.ShowPreviousPanel();
                lastSwipeTime = Time.time;
                isSwiping = false;
            }
        }
    }
}