using System;
using Oculus.Interaction;
using UnityEngine;

/// <summary>
/// Stores the magic book open state and drives its transition progress.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Visual controller for the book model, summon animation, scale/spin transition, and custom page visibility.")]
    [SerializeField] private MagicBookAppearanceView appearanceView;
    [SerializeField] private MagicBookPageController pageController;
    [SerializeField] private PlayerSpellCaster spellCaster;

    [Header("Transition")]
    [Tooltip("Duration in seconds for opening or closing the book.")]
    [Min(0.01f)]
    [SerializeField] private float transitionDuration = 0.45f;

    [Tooltip("If enabled, the book starts opened when the scene begins.")]
    [SerializeField] private bool openOnStart = false;

    [Header("Gesture Gate")]
    [Tooltip("Selector Unity Event Wrapper components from the book swipe gesture objects. These are enabled only when the book is fully open.")]
    [SerializeField] private SelectorUnityEventWrapper[] gestureEventWrappers;

    [Tooltip("If enabled, swipe gesture events are blocked until the book is fully open.")]
    [SerializeField] private bool enableGesturesOnlyWhenOpen = true;

    [Tooltip("Allows book swipe poses to change the selected magic element while page mode is disabled, including while the book is closed.")]
    [SerializeField] private bool enableElementSwipesOutsidePageMode = false;

    private float progress;
    private bool wantsOpen;
    private bool isPageMode;

    public float Progress => progress;
    public bool WantsOpen => wantsOpen;
    public bool IsOpen => wantsOpen && progress >= 0.999f;
    public bool IsVisible => wantsOpen || progress > 0.001f;
    public bool IsPageMode => isPageMode;

    public event Action<bool> PageModeChanged;

    /// <summary>
    /// Initializes the book state.
    /// </summary>
    private void Awake()
    {
        ResolveReferences();
        wantsOpen = openOnStart;
        progress = openOnStart ? 1f : 0f;

        if (appearanceView != null)
        {
            appearanceView.SetModelVisible(progress > 0.001f);
            appearanceView.ApplyProgress(progress);
        }

        ApplyGestureAvailability(true);
    }

    /// <summary>
    /// Updates the current transition progress toward the requested state.
    /// </summary>
    private void Update()
    {
        float targetProgress = wantsOpen ? 1f : 0f;

        if (Mathf.Approximately(progress, targetProgress))
            return;

        if (wantsOpen && appearanceView != null)
            appearanceView.SetModelVisible(true);

        float step = Time.deltaTime / transitionDuration;
        progress = Mathf.MoveTowards(progress, targetProgress, step);

        if (appearanceView != null)
        {
            appearanceView.ApplyProgress(progress);
        }

        ApplyGestureAvailability(false);

        if (!wantsOpen && progress <= 0.001f && appearanceView != null)
            appearanceView.SetModelVisible(false);
    }

    /// <summary>
    /// Toggles the book between open and closed states.
    /// </summary>
    public void ToggleBook()
    {
        SetOpen(!wantsOpen);
    }

    /// <summary>
    /// Requests the book to open.
    /// </summary>
    public void OpenBook()
    {
        SetOpen(true);
    }

    /// <summary>
    /// Requests the book to close.
    /// </summary>
    public void CloseBook()
    {
        SetOpen(false);
    }

    /// <summary>
    /// Sets whether the magic book should be open.
    /// </summary>
    /// <param name="open">True to open the book, false to close it.</param>
    public void SetOpen(bool open)
    {
        if (!open)
            SetPageMode(false);

        wantsOpen = open;

        ApplyGestureAvailability(false);

        if (wantsOpen && appearanceView != null)
        {
            appearanceView.SetModelVisible(true);
            appearanceView.ApplyProgress(progress);
        }
    }

    /// <summary>
    /// Toggles controller and gesture swipes between page turning and magic selection.
    /// </summary>
    public void TogglePageMode()
    {
        SetPageMode(!isPageMode);
    }

    /// <summary>
    /// Enables or disables page mode. Page mode cannot remain active while the book is closed.
    /// </summary>
    /// <param name="enabled">True to route swipes and the left stick to page turning.</param>
    public void SetPageMode(bool enabled)
    {
        bool nextValue = enabled && wantsOpen;

        if (isPageMode == nextValue)
            return;

        isPageMode = nextValue;
        ApplyGestureAvailability(false);
        PageModeChanged?.Invoke(isPageMode);
    }

    /// <summary>
    /// Handles a next-direction hand swipe according to the current interaction mode.
    /// </summary>
    public void HandleNextSwipe()
    {
        ResolveReferences();

        if (isPageMode)
        {
            pageController?.ShowNextSpread();
            return;
        }

        if (enableElementSwipesOutsidePageMode)
            spellCaster?.SelectNextMagicElement();
    }

    /// <summary>
    /// Handles a previous-direction hand swipe according to the current interaction mode.
    /// </summary>
    public void HandlePreviousSwipe()
    {
        ResolveReferences();

        if (isPageMode)
        {
            pageController?.ShowPreviousSpread();
            return;
        }

        if (enableElementSwipesOutsidePageMode)
            spellCaster?.SelectPreviousMagicElement();
    }

    /// <summary>
    /// Enables book gesture event wrappers only while the book is fully open.
    /// </summary>
    /// <param name="force">If true, applies the active state even if it already matches.</param>
    private void ApplyGestureAvailability(bool force)
    {
        if (gestureEventWrappers == null)
            return;

        bool shouldBeEnabled =
            !enableGesturesOnlyWhenOpen ||
            IsOpen ||
            (enableElementSwipesOutsidePageMode && !isPageMode);

        for (int i = 0; i < gestureEventWrappers.Length; i++)
        {
            MonoBehaviour wrapper = gestureEventWrappers[i];

            if (wrapper == null)
                continue;

            if (force || wrapper.enabled != shouldBeEnabled)
                wrapper.enabled = shouldBeEnabled;
        }
    }

    private void ResolveReferences()
    {
        if (pageController == null)
            pageController = GetComponent<MagicBookPageController>();

        if (spellCaster == null)
            spellCaster = FindAnyObjectByType<PlayerSpellCaster>();
    }
}
