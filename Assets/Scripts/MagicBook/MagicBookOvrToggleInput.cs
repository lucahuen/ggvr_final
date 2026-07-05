using UnityEngine;

/// <summary>
/// Reads OVR controller input and toggles the magic book.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookOvrToggleInput : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Magic book controller that will be toggled by this input component.")]
    [SerializeField] private MagicBookController bookController;

    [Header("Input")]
    [Tooltip("OVR raw button used to toggle the magic book. Default is Y on the left controller.")]
    [SerializeField] private OVRInput.RawButton toggleButton = OVRInput.RawButton.Y;

    [Tooltip("OVR controller that owns the toggle button. Default is LTouch.")]
    [SerializeField] private OVRInput.Controller controller = OVRInput.Controller.LTouch;

    private void Update()
    {
        if (bookController == null)
            return;

        if (OVRInput.GetDown(toggleButton, controller))
            bookController.ToggleBook();
    }
}