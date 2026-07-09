using Oculus.Interaction.Locomotion;
using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Responsible for managing the behavior and interactions of the start menu in the UI.
    /// Handles user inputs and transitions to other sections of the application as needed.
    /// </summary>
    public class StartMenuController : MonoBehaviour
    {
        [Header("Menu Settings")] [SerializeField]
        private GameObject menuPanel;

        [SerializeField] private Transform centerEyeAnchor;
        [SerializeField] private float distance = 0.3f;

        [Header("Movement Settings")] [SerializeField]
        private LocomotionTunneling locomotionTunneling;
        [SerializeField] TurningSetting turningSetting;
        
        /// <summary>
        /// Handles per-frame updates for the start menu controller.
        /// Checks for specific user input and triggers the appropriate menu interactions
        /// or transitions based on the current state and input from the LTouch controller.
        /// </summary>
        private void Update()
        {
            if (OVRInput.GetDown(OVRInput.Button.Start, OVRInput.Controller.LTouch))
            {
                ToggleMenu();
            }
        }

        /// <summary>
        /// Toggles the visibility of the menu panel in the start menu.
        /// When activated, positions the menu panel in front of the user and adjusts its orientation
        /// to face the user's center eye anchor.
        /// </summary>
        private void ToggleMenu()
        {
            var isActive = !menuPanel.activeSelf;
            menuPanel.SetActive(isActive);

            if (!isActive) return;
            var spawnPos = centerEyeAnchor.position
                           + centerEyeAnchor.forward * distance;

            spawnPos.y = centerEyeAnchor.position.y - 0.1f;
            menuPanel.transform.position = spawnPos;
            menuPanel.transform.LookAt(centerEyeAnchor);
            menuPanel.transform.Rotate(0, 180, 0);
        }

        /// <summary>
        /// Updates the movement strength curve used in locomotion tunneling based on the
        /// new value provided by the slider.
        /// </summary>
        /// <param name="value">The new value to apply to the last key of the movement strength curve.</param>
        public void OnSliderChanged(float value)
        {
            var curve = locomotionTunneling.MovementStrength;
            var keys = curve.keys;

            if (keys.Length == 0) return;

            keys[^1].value = value;
            curve.keys = keys;
            locomotionTunneling.MovementStrength = curve;
        }

        /// <summary>
        /// Updates the turning style of the controller based on the toggle state.
        /// When the toggle is enabled, snap turning is applied; otherwise, smooth turning is used.
        /// </summary>
        /// <param name="isOn">Indicates whether the snap turning toggle is enabled (true) or disabled (false).</param>
        public void OnSnapToggleChanged(bool isOn)
        {
            var style = isOn ? TurningSetting.RotationStyle.Snap : TurningSetting.RotationStyle.Smooth;
            turningSetting.ControllerTurn.Value = style;
        }
    }
}