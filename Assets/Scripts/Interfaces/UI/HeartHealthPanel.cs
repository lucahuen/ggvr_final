using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Represents a UI panel for monitoring and managing the player's heart-based health system.
    /// </summary>
    /// <remarks>
    /// This class extends the functionality of the WristMenuPanel to provide methods for modifying
    /// and animating the player's heart health.
    /// </remarks>
    public class HeartHealthPanel : WristMenuPanel
    {
        [Header("Heart Settings")] [SerializeField]
        private GameObject heartPrefab;

        [SerializeField] private int maxHearts = 5;
        [SerializeField] private float ringRadius = 0.04f; // Radius des Rings
        [SerializeField] private float heartSize = 0.015f; // Größe jedes Herzens

        [Header("Colors")] [SerializeField] private Color fullHeartColor = Color.red;
        [SerializeField] private Color emptyHeartColor = new Color(0.3f, 0.3f, 0.3f);
        [SerializeField] private Color lostHeartColor = new Color(1f, 0.2f, 0.2f);


        [Header("Animation")] [SerializeField] private float beatDuration = 0.3f;
        [SerializeField] private float beatScale = 1.3f;

        private List<HeartIcon> hearts = new();
        private readonly Dictionary<HeartIcon, Coroutine> activeAnimations = new();
        private int currentHearts;

        /// <summary>
        /// Initializes the HeartHealthPanel by spawning the hearts in a ring around the wrist.
        /// </summary>
        private void Start()
        {
            currentHearts = maxHearts;
            SpawnHeartsInRing();
        }

        /// <summary>
        /// Creates and positions heart icons in a circular formation around the wrist menu panel.
        /// Destroys any previously spawned heart icons and repopulates the list with newly instantiated hearts.
        /// </summary>
        private void SpawnHeartsInRing()
        {
            foreach (var heart in hearts.Where(heart => heart != null))
            {
                Destroy(heart.gameObject);
            }

            hearts.Clear();

            for (var i = 0; i < maxHearts; i++)
            {
                var angle = (360f / maxHearts) * i - 90f; // Start oben
                var radians = angle * Mathf.Deg2Rad;

                var localPos = new Vector3(
                    Mathf.Cos(radians) * ringRadius,
                    Mathf.Sin(radians) * ringRadius,
                    0f
                );

                var heartObj = Instantiate(heartPrefab, transform);
                heartObj.transform.localPosition = localPos;
                heartObj.transform.localScale = Vector3.one * heartSize;

                heartObj.transform.localRotation = Quaternion.Euler(0, 0, angle + 90f);

                var heartIcon = heartObj.GetComponent<HeartIcon>();
                if (heartIcon == null)
                    heartIcon = heartObj.AddComponent<HeartIcon>();

                heartIcon.Initialize(fullHeartColor, emptyHeartColor);
                heartIcon.SetFull(i < currentHearts);
                hearts.Add(heartIcon);
            }
        }

        // ============ Public API ============

        /// <summary>
        /// Sets the current health of the player.
        /// </summary>
        /// <param name="newHearts">Number of hearts to set</param>
        public void SetHealth(int newHearts)
        {
            var previousHearts = currentHearts;
            currentHearts = Mathf.Clamp(newHearts, 0, maxHearts);

            UpdateHeartDisplay();
        }

        /// <summary>
        /// Lose a heart.
        /// </summary>
        public void LoseHeart()
        {
            if (currentHearts <= 0) return;

            var lostIndex = currentHearts - 1;
            currentHearts--;

            StartAnimation(hearts[lostIndex], HeartLoseAnimation(lostIndex));
            UpdateHeartDisplay();
        }

        /// <summary>
        /// Gain a heart.
        /// </summary>
        public void GainHeart()
        {
            if (currentHearts >= maxHearts) return;

            currentHearts++;
            var gainedIndex = currentHearts - 1;

            hearts[gainedIndex].SetFull(true);
            StartAnimation(hearts[gainedIndex], HeartBeatAnimation(hearts[gainedIndex]));
        }

        /// <summary>
        /// Set the maximum number of hearts.
        /// </summary>
        /// <param name="newMaxHearts">New maximal number of hearts</param>
        public void SetMaxHearts(int newMaxHearts)
        {
            this.maxHearts = Mathf.Max(1, newMaxHearts);
            currentHearts = Mathf.Min(currentHearts, this.maxHearts);
            SpawnHeartsInRing();
        }

        /// <summary>
        /// Updates the display of the hearts.
        /// </summary>
        private void UpdateHeartDisplay()
        {
            for (var i = 0; i < hearts.Count; i++)
            {
                var shouldBeFull = i < currentHearts;
                hearts[i].SetFull(shouldBeFull);
            }
        }

        /// <summary>
        /// Starts an animation for a heart.
        /// </summary>
        /// <param name="heart">Heart to be animated</param>
        /// <param name="heartAnimation">Animation for the heart</param>
        private void StartAnimation(HeartIcon heart, IEnumerator heartAnimation)
        {
            if (activeAnimations.TryGetValue(heart, out var existing) && existing != null)
            {
                StopCoroutine(existing);
                heart.MeshTransform.localScale = heart.OriginalScale;
            }

            activeAnimations[heart] = StartCoroutine(heartAnimation);
        }

        /// <summary>
        /// Animation for a heart loss.
        /// </summary>
        /// <param name="index">Index of the heart to animate</param>
        /// <returns></returns>
        private IEnumerator HeartLoseAnimation(int index)
        {
            if (index >= hearts.Count) yield break;

            var heart = hearts[index];
            var animTransform = heart.MeshTransform;
            var originalScale = heart.OriginalScale;
            var elapsed = 0f;

            while (elapsed < beatDuration)
            {
                elapsed += Time.deltaTime;
                var t = elapsed / beatDuration;
                var scale = Mathf.Lerp(1f, 0.1f, t);
                animTransform.localScale = originalScale * scale;
                yield return null;
            }

            heart.SetFull(false);
            animTransform.localScale = originalScale;
            activeAnimations.Remove(heart);
        }

        /// <summary>
        /// Animation for a heart gain.
        /// </summary>
        /// <param name="heart">Heart to animate</param>
        /// <returns></returns>
        private IEnumerator HeartBeatAnimation(HeartIcon heart)
        {
            var animTransform = heart.MeshTransform;
            var originalScale = heart.OriginalScale;
            var elapsed = 0f;

            while (elapsed < beatDuration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.PingPong(elapsed / beatDuration * 2f, 1f);
                animTransform.localScale = originalScale * Mathf.Lerp(1f, beatScale, t);
                yield return null;
            }

            animTransform.localScale = originalScale;
            activeAnimations.Remove(heart);
        }

        /// <summary>
        /// Animation for the pulsating effect when the panel is shown.
        /// </summary>
        protected override void OnShow()
        {
            // Puls-Animation beim Einblenden
            StartCoroutine(PulseAllHearts());
        }

        /// <summary>
        /// Animation for the pulsating effect when the panel is hidden.
        /// </summary>
        /// <returns>Time to Wait</returns>
        private IEnumerator PulseAllHearts()
        {
            foreach (var heart in hearts)
            {
                StartCoroutine(HeartBeatAnimation(heart));
                yield return new WaitForSeconds(0.05f);
            }
        }
    }
}