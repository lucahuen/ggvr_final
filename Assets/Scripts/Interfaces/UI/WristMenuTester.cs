using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Interfaces.UI
{
    /// <summary>
    /// A test utility class for interacting with and evaluating the behavior of wrist menus
    /// within a Unity scene. This class is intended for use during development and testing
    /// to validate the functionality and user interactions of wrist-based UI elements.
    /// </summary>
    public class WristMenuTester : MonoBehaviour
    {
        private HeartHealthPanel _healthPanel;
        private bool _isReady = false;
        private TimerPanel timerPanel;

        /// <summary>
        /// Called when the script instance is being loaded. This method is used to check
        /// the initialization state of the WristMenuManager. If the manager is already
        /// initialized, it proceeds to call the Initialize method. Otherwise, it subscribes
        /// to the OnInitialized event to ensure initialization logic is executed once
        /// the manager is ready.
        /// </summary>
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

        /// <summary>
        /// Initializes the test utility by retrieving references to the necessary UI elements.
        /// </summary>
        private void Initialize()
        {
            _healthPanel = WristMenuManager.Instance.GetPanel<HeartHealthPanel>("health");
            timerPanel = WristMenuManager.Instance.GetPanel<TimerPanel>("timer");
            _isReady = true;
        }

        /// <summary>
        /// Unsubscribes from the OnInitialized event when the script instance is being destroyed.
        /// </summary>
        private void OnDestroy()
        {
            if (WristMenuManager.Instance != null)
                WristMenuManager.Instance.OnInitialized -= Initialize;
        }

        /// <summary>
        /// Updates the test utility's behavior. This method checks for keyboard input to trigger'
        /// </summary>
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
            if (Keyboard.current[Key.Space].wasPressedThisFrame)
                timerPanel.StartTimer(10);
            if (Keyboard.current[Key.Backspace].wasPressedThisFrame)
                
                Debug.Log($"Input Devices: {string.Join(", ", InputSystem.devices.Select(d => d.name))}");
        }
    }
}