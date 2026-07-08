using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Represents a UI panel for a countdown timer, extending the functionality of the WristMenuPanel.
    /// Allows starting, pausing, resuming, and stopping a timer with configurable duration.
    /// </summary>
    public class TimerPanel : WristMenuPanel
    {
        [Header("Timer Settings")] [Tooltip("Duration of the timer in seconds.")] [SerializeField]
        private float timerDuration = 100f;

        [Header("Display Settings")]
        [Tooltip("Offset from this panel's origin at which the timer label is placed (local space).")]
        [SerializeField]
        private Vector3 displayOffset = new(0f, 0.08f, 0f);

        [SerializeField] private float fontSize = 0.1f;
        [SerializeField] private Color textColor = Color.white;

        [Header("References")]
        [Tooltip("Assign CenterEyeAnchor so the timer display faces the player's head.")]
        [SerializeField]
        private Transform centerEyeAnchor;

        // ── Runtime state ──────────────────────────────────────────────────────────
        private GameObject displayRoot;
        private TextMeshPro timerText;
        private float remainingTime;
        private bool isRunning;
        private Coroutine timerCoroutine;

        // ── Events ─────────────────────────────────────────────────────────────────
        public event Action OnTimerFinished;

        // ── Unity ──────────────────────────────────────────────────────────────────

        private void Start()
        {
            CreateDisplay();
        }

        /// <summary>
        /// Rotates the display toward the CenterEyeAnchor every frame.
        /// </summary>
        private void LateUpdate()
        {
            if (displayRoot == null || centerEyeAnchor == null) return;

            var direction = centerEyeAnchor.position - displayRoot.transform.position;
            if (direction.sqrMagnitude > 0.0001f)
                displayRoot.transform.rotation = Quaternion.LookRotation(-direction.normalized, Vector3.up);
        }

        // ── Public API ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Starts the countdown with the duration configured in the Inspector.
        /// </summary>
        public void StartTimer()
        {
            StartTimer(timerDuration);
        }

        /// <summary>
        /// Starts the countdown with a custom duration in seconds.
        /// </summary>
        /// <param name="seconds">Duration of the countdown in seconds.</param>
        public void StartTimer(float seconds)
        {
            if (timerCoroutine != null)
                StopCoroutine(timerCoroutine);

            timerDuration = seconds;
            remainingTime = seconds;
            isRunning = true;
            UpdateDisplay();
            timerCoroutine = StartCoroutine(CountdownRoutine());
        }

        /// <summary>
        /// Pauses or resumes the running timer.
        /// </summary>
        public void SetPaused(bool paused)
        {
            isRunning = !paused;
        }

        /// <summary>
        /// Stops and resets the timer.
        /// </summary>
        public void StopTimer()
        {
            if (timerCoroutine != null)
            {
                StopCoroutine(timerCoroutine);
                timerCoroutine = null;
            }

            isRunning = false;
            remainingTime = 0f;
            UpdateDisplay();
        }

        // ── WristMenuPanel overrides ───────────────────────────────────────────────

        protected override void OnShow()
        {
            if (displayRoot != null)
                displayRoot.SetActive(true);
        }

        protected override void OnHide()
        {
            if (displayRoot != null)
                displayRoot.SetActive(false);
        }

        // ── Private helpers ────────────────────────────────────────────────────────

        /// <summary>
        /// Creates the world-space GameObject that holds the TextMeshPro label.
        /// </summary>
        private void CreateDisplay()
        {
            displayRoot = new GameObject("TimerDisplay");
            displayRoot.transform.SetParent(transform, false);
            displayRoot.transform.localPosition = displayOffset;

            var textObj = new GameObject("TimerText");
            textObj.transform.SetParent(displayRoot.transform, false);
            textObj.transform.localPosition = Vector3.zero;

            timerText = textObj.AddComponent<TextMeshPro>();
            timerText.fontSize = fontSize;
            timerText.color = textColor;
            timerText.alignment = TextAlignmentOptions.Center;
            timerText.autoSizeTextContainer = false;

            var rect = textObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0.1f, 0.04f);

            UpdateDisplay();
        }

        /// <summary>
        /// Coroutine that counts down and updates the display each frame.
        /// </summary>
        private IEnumerator CountdownRoutine()
        {
            while (remainingTime > 0f)
            {
                if (isRunning)
                {
                    remainingTime -= Time.deltaTime;
                    if (remainingTime < 0f) remainingTime = 0f;
                    UpdateDisplay();
                }

                yield return null;
            }

            isRunning = false;
            UpdateDisplay();
            OnTimerFinished?.Invoke();
            timerCoroutine = null;
        }

        /// <summary>
        /// Formats the remaining time and writes it to the TMP label.
        /// </summary>
        private void UpdateDisplay()
        {
            if (timerText == null) return;

            var totalSeconds = Mathf.CeilToInt(remainingTime);
            var minutes = totalSeconds / 60;
            var seconds = totalSeconds % 60;

            timerText.text = minutes > 0
                ? $"{minutes}:{seconds:D2}"
                : $"{seconds}s";
        }
    }
}