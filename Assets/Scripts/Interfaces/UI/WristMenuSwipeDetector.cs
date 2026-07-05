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
        [Tooltip("Minimal horizontal Threshold to trigger a swipe (in meters)")]
        [SerializeField] private float swipeThreshold = 0.08f;

        [Tooltip("Maximal vertical Tolerance (in meters)")]
        [SerializeField] private float verticalTolerance = 0.04f;

        [Tooltip("Time window in seconds to complete the swipe gesture")]
        [SerializeField] private float swipeTimeWindow = 0.4f;

        [Tooltip("Cooldown between swipes in seconds")]
        [SerializeField] private float swipeCooldown = 0.5f;

        [Header("Tracking")]
        [Tooltip("Tracking point, e.g. finger tip or wrist")]
        [SerializeField] private Transform trackedPoint;

        [Tooltip("An optional anchor point for the menu. If set, the swipe will only be detected when the tracked point is within a certain distance from this anchor.")]
        [SerializeField] private Transform menuAnchor;

        [Tooltip("Maximum distance from the anchor point (in meters) before the swipe is considered.")]
        [SerializeField] private float anchorProximityRadius = 0.15f;

        private Vector3 swipeStartPos;
        private float swipeStartTime;
        private bool isSwiping;
        private float lastSwipeTime = -999f;

        /// <summary>
        /// Updates the swipe detection mechanism by tracking the position of the specified
        /// swipe point and evaluating horizontal swipe gestures within the defined thresholds.
        /// If a valid swipe direction is detected, it triggers navigation to the next or previous
        /// panel in the WristMenuManager.
        /// The update checks the following:
        /// 1. Verifies the presence of required components (`trackedPoint` and WristMenuManager).
        /// 2. Ensures the tracked point is within the proximity radius of the optional anchor point, if set.
        /// 3. Evaluates the swipe gesture against the specified horizontal threshold, vertical tolerance,
        /// and time window.
        /// 4. Applies a cooldown interval between consecutive swipes to prevent unintended double activation.
        /// This method should be called every frame to continuously monitor and process swipe input.
        /// </summary>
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