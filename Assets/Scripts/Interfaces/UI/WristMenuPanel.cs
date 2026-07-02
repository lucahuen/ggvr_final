using UnityEngine;

namespace Interfaces.UI
{
    public abstract class WristMenuPanel : MonoBehaviour
    {
        [SerializeField] private string panelId;

        public string PanelId => panelId;

        // Validierung im Editor
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(panelId))
            {
                Debug.LogWarning($"[WristMenuPanel] '{gameObject.name}' hat keine Panel ID!");
            }
        }

        public virtual void Show()
        {
            gameObject.SetActive(true);
            OnShow();
        }

        public virtual void Hide()
        {
            OnHide();
            gameObject.SetActive(false);
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
    }
}