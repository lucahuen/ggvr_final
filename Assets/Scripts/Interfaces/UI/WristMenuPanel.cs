using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Represents an abstract base class for wrist menu panels in a user interface system.
    /// </summary>
    /// <remarks>
    /// This class provides core functionality for showing and hiding panels and serves as a base
    /// class for specialized implementations of wrist menu panels. Derived classes can override
    /// behavior by implementing <c>OnShow</c> and <c>OnHide</c>.
    /// </remarks>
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