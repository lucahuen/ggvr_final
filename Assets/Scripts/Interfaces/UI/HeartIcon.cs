using UnityEngine;

namespace Interfaces.UI
{
    public class HeartIcon : MonoBehaviour
    {
        [Header("Referenzen")]
        [SerializeField] private Renderer _renderer;        // Manuell im Inspector zuweisen
        [SerializeField] private Transform _meshTransform;  // Für Animationen

        private Color _fullColor;
        private Color _emptyColor;
        private bool _isFull;

        private void Awake()
        {
            // Automatisch suchen falls nicht im Inspector gesetzt
            if (_renderer == null)
            {
                // Erst auf diesem GameObject suchen
                _renderer = GetComponent<Renderer>();
            }

            if (_renderer == null)
            {
                // Dann in Kindern suchen
                _renderer = GetComponentInChildren<Renderer>();
            }

            if (_renderer == null)
            {
                Debug.LogError($"[HeartIcon] Kein Renderer gefunden auf '{gameObject.name}' " +
                               $"oder seinen Kindern!");
            }

            // MeshTransform für Animationen
            if (_meshTransform == null && _renderer != null)
            {
                _meshTransform = _renderer.transform;
            }
        }

        public void Initialize(Color fullColor, Color emptyColor)
        {
            _fullColor = fullColor;
            _emptyColor = emptyColor;

            // Material instanzieren damit Farben unabhängig sind
            if (_renderer != null)
            {
                _renderer.material = new Material(_renderer.material);
            }
        }

        public void SetFull(bool full)
        {
            _isFull = full;

            if (_renderer != null)
            {
                _renderer.material.color = full ? _fullColor : _emptyColor;
            }
        }

        public bool IsFull => _isFull;

        // Für Animationen im HeartHealthPanel
        public Transform MeshTransform => _meshTransform != null 
            ? _meshTransform 
            : transform;
    }
}