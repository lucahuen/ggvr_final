using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Represents a heart-shaped icon that can visually indicate a full or empty state.
    /// </summary>
    public class HeartIcon : MonoBehaviour
    {
        [Header("References")] [SerializeField]
        private Renderer heartRenderer;

        [SerializeField] private Transform meshTransform;

        private Color fullColor;
        private Color emptyColor;
        private bool isFull;
        private Vector3 originalScale;


        /// <summary>
        /// Initializes internal references and ensures required components are assigned.
        /// Sets up the original scale of the heart icon's mesh transform.
        /// Logs an error if a Renderer component is not found on the object or its children.
        /// </summary>
        private void Awake()
        {
            if (heartRenderer == null)
            {
                heartRenderer = GetComponent<Renderer>();
            }

            if (heartRenderer == null)
            {
                heartRenderer = GetComponentInChildren<Renderer>();
            }

            if (heartRenderer == null)
            {
                Debug.LogError($"[HeartIcon] Kein Renderer gefunden auf '{gameObject.name}' " +
                               $"oder seinen Kindern!");
            }

            if (meshTransform == null && heartRenderer != null)
            {
                meshTransform = heartRenderer.transform;
            }

            originalScale = meshTransform.localScale;
        }

        /// <summary>
        /// Initializes the HeartIcon with the specified colors for full and empty states.
        /// </summary>
        /// <param name="full">The color to be used when the heart is full.</param>
        /// <param name="empty">The color to be used when the heart is empty.</param>
        public void Initialize(Color full, Color empty)
        {
            fullColor = full;
            emptyColor = empty;

            if (heartRenderer != null)
            {
                heartRenderer.material = new Material(heartRenderer.material);
            }
        }

        /// <summary>
        /// Sets the state of the heart icon to full or empty.
        /// </summary>
        /// <param name="full">A boolean value indicating whether the heart should be displayed as full (true) or empty (false).</param>
        public void SetFull(bool full)
        {
            isFull = full;

            if (heartRenderer != null)
            {
                heartRenderer.material.color = full ? fullColor : emptyColor;
            }
        }

        public bool IsFull => isFull;

        public Vector3 OriginalScale => originalScale;

        public Transform MeshTransform => meshTransform != null
            ? meshTransform
            : transform;
    }
}