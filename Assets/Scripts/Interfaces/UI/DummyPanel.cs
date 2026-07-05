using UnityEngine;

namespace Interfaces.UI
{
    public class DummyPanel : WristMenuPanel
    {
        private void Start()
        {
            Debug.Log($"[DummyPanel] '{gameObject.name}' mit ID '{PanelId}' gestartet!");
            StartDummyText();
        }

        private void StartDummyText()
        {
            var textObject = new GameObject("DummyText");
            textObject.transform.SetParent(transform);
            textObject.transform.localPosition = Vector3.zero;
            textObject.AddComponent<TextMesh>();
            textObject.GetComponent<TextMesh>().text = "DummyText";
            
            textObject.GetComponent<TextMesh>().fontSize = 10;
            textObject.GetComponent<TextMesh>().color = Color.white;
            textObject.GetComponent<TextMesh>().anchor = TextAnchor.UpperLeft;
            textObject.GetComponent<TextMesh>().alignment = TextAlignment.Left;
            textObject.GetComponent<TextMesh>().lineSpacing = 1;
            
        }
    }
}