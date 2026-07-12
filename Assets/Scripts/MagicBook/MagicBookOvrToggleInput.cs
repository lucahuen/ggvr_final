using System.Collections.Generic;
using Oculus.Interaction.Input;
using Oculus.Interaction.Locomotion;
using UnityEngine;

/// <summary>
/// Reads the left controller and owns book-mode input arbitration.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookOvrToggleInput : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Magic book controller that will be toggled by this input component.")]
    [SerializeField] private MagicBookController bookController;

    [Tooltip("Page controller used by the held left thumbstick.")]
    [SerializeField] private MagicBookPageController pageController;

    [Header("Input")]
    [Tooltip("OVR raw button used to toggle the magic book. Default is Y on the left controller.")]
    [SerializeField] private OVRInput.RawButton toggleButton = OVRInput.RawButton.Y;

    [Tooltip("OVR controller that owns the toggle button. Default is LTouch.")]
    [SerializeField] private OVRInput.Controller controller = OVRInput.Controller.LTouch;

    [Tooltip("Physical left-thumbstick click used to enter or leave page mode.")]
    [SerializeField] private OVRInput.RawButton pageModeButton = OVRInput.RawButton.LThumbstick;

    [Header("Page Thumbstick")]
    [Range(0.1f, 1f)]
    [SerializeField] private float pageStickThreshold = 0.65f;

    [Min(0.05f)]
    [SerializeField] private float pageRepeatInterval = 0.3f;

    [Header("Locomotion Conflict")]
    [Tooltip("Optional explicit Meta slide behaviours. If empty, left-hand SlideLocomotionBroadcaster components are found automatically.")]
    [SerializeField] private MonoBehaviour[] leftStickMovementBehaviours;

    private readonly List<BehaviourState> movementStates = new List<BehaviourState>();
    private float nextPageTime;
    private int heldPageDirection;

    private void Awake()
    {
        if (pageController == null && bookController != null)
            pageController = bookController.GetComponent<MagicBookPageController>();
    }

    private void OnEnable()
    {
        if (bookController != null)
        {
            bookController.PageModeChanged += HandlePageModeChanged;

            if (bookController.IsPageMode)
                HandlePageModeChanged(true);
        }
    }

    private void OnDisable()
    {
        if (bookController != null)
            bookController.PageModeChanged -= HandlePageModeChanged;

        bookController?.SetPageMode(false);
        RestoreMovementBehaviours();
    }

    private void Update()
    {
        if (bookController == null)
            return;

        if (OVRInput.GetDown(toggleButton, controller))
            bookController.ToggleBook();

        if (OVRInput.GetDown(pageModeButton, controller) && bookController.WantsOpen)
            bookController.TogglePageMode();

        UpdatePageStick();

        if (bookController.IsPageMode)
            EnforceMovementDisabled();
    }

    private void UpdatePageStick()
    {
        if (!bookController.IsPageMode || pageController == null)
        {
            heldPageDirection = 0;
            return;
        }

        Vector2 stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, controller);
        int direction = stick.x >= pageStickThreshold
            ? 1
            : stick.x <= -pageStickThreshold
                ? -1
                : 0;

        if (direction == 0)
        {
            heldPageDirection = 0;
            return;
        }

        float now = Time.unscaledTime;
        bool directionChanged = direction != heldPageDirection;

        if (!directionChanged && now < nextPageTime)
            return;

        heldPageDirection = direction;
        nextPageTime = now + pageRepeatInterval;

        if (direction > 0)
            pageController.ShowNextSpread();
        else
            pageController.ShowPreviousSpread();
    }

    private void HandlePageModeChanged(bool enabled)
    {
        heldPageDirection = 0;

        if (enabled)
            DisableMovementBehaviours();
        else
            RestoreMovementBehaviours();
    }

    private void DisableMovementBehaviours()
    {
        RestoreMovementBehaviours();
        ResolveMovementBehaviours();

        for (int i = 0; i < leftStickMovementBehaviours.Length; i++)
        {
            MonoBehaviour behaviour = leftStickMovementBehaviours[i];

            if (behaviour == null)
                continue;

            if (behaviour is not SlideLocomotionBroadcaster slide)
                continue;

            movementStates.Add(new BehaviourState(
                slide,
                slide.HorizontalDeadZone,
                slide.VerticalDeadZone));
            MuteSlideAxis(slide);
        }
    }

    private void RestoreMovementBehaviours()
    {
        for (int i = 0; i < movementStates.Count; i++)
        {
            BehaviourState state = movementStates[i];

            if (state.Broadcaster != null)
            {
                state.Broadcaster.HorizontalDeadZone = state.HorizontalCurve;
                state.Broadcaster.VerticalDeadZone = state.VerticalCurve;
            }
        }

        movementStates.Clear();
    }

    /// <summary>
    /// Keeps Meta slide locomotion disabled while page mode remains active. Some Meta
    /// locomotion components can be re-enabled by their own interaction lifecycle.
    /// </summary>
    private void EnforceMovementDisabled()
    {
        if (leftStickMovementBehaviours == null || leftStickMovementBehaviours.Length == 0)
            ResolveMovementBehaviours();

        for (int i = 0; i < leftStickMovementBehaviours.Length; i++)
        {
            if (leftStickMovementBehaviours[i] is SlideLocomotionBroadcaster slide)
                MuteSlideAxis(slide);
        }
    }

    private static void MuteSlideAxis(SlideLocomotionBroadcaster slide)
    {
        AnimationCurve zero = AnimationCurve.Constant(-1f, 1f, 0f);
        slide.HorizontalDeadZone = zero;
        slide.VerticalDeadZone = zero;
    }

    private void ResolveMovementBehaviours()
    {
        if (leftStickMovementBehaviours != null && leftStickMovementBehaviours.Length > 0)
            return;

        SlideLocomotionBroadcaster[] slideBroadcasters =
            FindObjectsByType<SlideLocomotionBroadcaster>(
            FindObjectsInactive.Include);

        List<MonoBehaviour> matches = new List<MonoBehaviour>();

        for (int i = 0; i < slideBroadcasters.Length; i++)
        {
            SlideLocomotionBroadcaster candidate = slideBroadcasters[i];
            if (candidate == null)
                continue;

            // Do not read ControllerRef.Handedness here. Meta's getter throws when a
            // ControllerRef exists but its internal controller was not injected yet.
            // ComprehensiveRig names its left/right locomotion branches explicitly,
            // which is stable even while the rig is still being initialized.
            string hierarchyPath = GetHierarchyPath(candidate.transform);
            bool explicitlyRight = hierarchyPath.IndexOf(
                "right",
                System.StringComparison.OrdinalIgnoreCase) >= 0;

            if (explicitlyRight)
                continue;

            matches.Add(candidate);
        }

        leftStickMovementBehaviours = matches.ToArray();

        if (leftStickMovementBehaviours.Length == 0)
        {
            Debug.LogWarning(
                "[MagicBookInput] No left SlideLocomotionBroadcaster was found. " +
                "Assign the Meta left-stick slide behaviour explicitly.");
        }
    }

    private static string GetHierarchyPath(Transform transformToInspect)
    {
        System.Text.StringBuilder path = new System.Text.StringBuilder();

        for (Transform current = transformToInspect; current != null; current = current.parent)
        {
            if (path.Length > 0)
                path.Append('/');

            path.Append(current.name);
        }

        return path.ToString();
    }

    private readonly struct BehaviourState
    {
        public BehaviourState(
            SlideLocomotionBroadcaster broadcaster,
            AnimationCurve horizontalCurve,
            AnimationCurve verticalCurve)
        {
            Broadcaster = broadcaster;
            HorizontalCurve = horizontalCurve;
            VerticalCurve = verticalCurve;
        }

        public SlideLocomotionBroadcaster Broadcaster { get; }
        public AnimationCurve HorizontalCurve { get; }
        public AnimationCurve VerticalCurve { get; }
    }
}
