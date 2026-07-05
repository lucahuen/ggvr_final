using TMPro;
using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Represents a dummy panel in the user interface system.
    /// </summary>
    /// <remarks>
    /// This class inherits from <c>WristMenuPanel</c> and serves as a placeholder or
    /// default implementation of a wrist menu panel in the UI.
    /// It can be extended or used as-is depending on the application's requirements.
    /// </remarks>
    public class DummyPanel : WristMenuPanel
    {
        [Header("Ring Text Settings")] [SerializeField]
        private string ringText = "HALLO WELT * ";

        [SerializeField] private float radius = 0.06f;
        [SerializeField] private float fontSize = 0.01f;
        [SerializeField] private Color textColor = Color.white;

        /// <summary>
        /// Creates a ring of text objects around the center of the panel.
        /// </summary>
        private void Start()
        {
            Debug.Log($"[DummyPanel] '{gameObject.name}' mit ID '{PanelId}' gestartet!");
            CreateRingText();
        }

        /// <summary>
        /// Generates a circular arrangement of individual text elements based on the specified
        /// ring text, radius, font size, and color. Each character in the ring text is positioned
        /// equidistantly around the circle, with individual rotation applied to align with the circle's curve.
        /// </summary>
        /// <remarks>
        /// This method creates a series of <c>TextMeshPro</c> objects, each representing a single character
        /// from the provided ring text. The characters are distributed in a circular fashion with a configurable
        /// radius. Each character is independently rotated to maintain proper alignment along the circumference.
        /// </remarks>
        private void CreateRingText()
        {
            var anglePerChar = 360f / ringText.Length;

            for (var i = 0; i < ringText.Length; i++)
            {
                var angleDeg = i * anglePerChar;
                var angleRad = angleDeg * Mathf.Deg2Rad;

                var localPos = new Vector3(
                    Mathf.Sin(angleRad) * radius,
                    Mathf.Cos(angleRad) * radius,
                    0f
                );

                var charObject = new GameObject($"Char_{i}_{ringText[i]}");
                charObject.transform.SetParent(transform, false);
                charObject.transform.localPosition = localPos;

                charObject.transform.localRotation = Quaternion.Euler(0f, 0f, -angleDeg);

                var tmp = charObject.AddComponent<TextMeshPro>();
                tmp.text = ringText[i].ToString();
                tmp.fontSize = fontSize;
                tmp.color = textColor;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.autoSizeTextContainer = false;

                var rect = charObject.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(0.02f, 0.02f);
            }
        }
    }
}