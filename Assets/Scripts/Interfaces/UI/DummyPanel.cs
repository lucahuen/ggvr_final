using TMPro;
using UnityEngine;

namespace Interfaces.UI
{
    public class DummyPanel : WristMenuPanel
    {
        [Header("Ring Text Settings")] [SerializeField]
        private string ringText = "HALLO WELT * ";

        [SerializeField] private float radius = 0.06f;
        [SerializeField] private float fontSize = 0.01f;
        [SerializeField] private Color textColor = Color.white;

        private void Start()
        {
            Debug.Log($"[DummyPanel] '{gameObject.name}' mit ID '{PanelId}' gestartet!");
            CreateRingText();
        }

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