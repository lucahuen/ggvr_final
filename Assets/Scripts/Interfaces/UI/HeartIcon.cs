using UnityEngine;

namespace Interfaces.UI
{
    public class HeartIcon : MonoBehaviour
    {
        [Header("Referenzen")] [SerializeField]
        private Renderer heartRenderer;

        [SerializeField] private Transform meshTransform;

        private Color fullColor;
        private Color emptyColor;
        private bool isFull;
        private Vector3 originalScale;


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

        public void Initialize(Color full, Color empty)
        {
            fullColor = full;
            emptyColor = empty;

            if (heartRenderer != null)
            {
                heartRenderer.material = new Material(heartRenderer.material);
            }
        }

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