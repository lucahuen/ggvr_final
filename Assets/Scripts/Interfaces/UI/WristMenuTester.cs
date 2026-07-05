using UnityEngine;
using UnityEngine.InputSystem;

namespace Interfaces.UI
{
    public class WristMenuTester : MonoBehaviour
    {
        private HeartHealthPanel _healthPanel;
        private bool _isReady = false;

        private void Start()
        {
            var manager = WristMenuManager.Instance;

            if (manager.IsInitialized)
            {
                // Manager war schon fertig (z. B. bei Script Execution Order)
                Initialize();
            }
            else
            {
                manager.OnInitialized += Initialize;
            }
        }

        private void Initialize()
        {
            _healthPanel = WristMenuManager.Instance.GetPanel<HeartHealthPanel>("health");
            _isReady = true;
        }

        private void OnDestroy()
        {
            if (WristMenuManager.Instance != null)
                WristMenuManager.Instance.OnInitialized -= Initialize;
        }

        private void Update()
        {
            // Tastatur zum Testen
            if (Keyboard.current == null) return;
            if (Keyboard.current[Key.Digit1].wasPressedThisFrame)
            {
                _healthPanel.LoseHeart();
                Debug.Log("Herz verloren!");
            }

            if (Keyboard.current[Key.Digit2].wasPressedThisFrame)
            {
                _healthPanel.GainHeart();
                Debug.Log("Herz gewonnen!");
            }

            if (Keyboard.current[Key.Digit3].wasPressedThisFrame)
            {
                _healthPanel.SetHealth(3);
                Debug.Log("Leben auf 3 gesetzt!");
            }

            if (Keyboard.current[Key.RightArrow].wasPressedThisFrame)
                WristMenuManager.Instance.ShowNextPanel();

            if (Keyboard.current[Key.LeftArrow].wasPressedThisFrame)
                WristMenuManager.Instance.ShowPreviousPanel();
        }
    }
}