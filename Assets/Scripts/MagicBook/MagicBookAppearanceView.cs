using UnityEngine;

/// <summary>
/// Visualizes the magic book appearance progress using scale, spin, offset,
/// optional sampling of the imported book animation, and delayed custom page visibility.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookAppearanceView : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Root transform used for the summon scale/spin/offset animation. Usually MagicBookVisual.")]
    [SerializeField] private Transform visualRoot;

    [Tooltip("Main book model root that is enabled/disabled when the book appears or disappears. Usually Magic Book.")]
    [SerializeField] private GameObject modelRoot;

    [Tooltip("Animator on the imported Magic Book model. Used only for sampling the opening animation.")]
    [SerializeField] private Animator bookAnimator;

    [Tooltip("Root object for custom page geometry and custom page content. This becomes visible near the end of the summon animation.")]
    [SerializeField] private GameObject customPagesRoot;

    [Header("Summon Visuals")]
    [Tooltip("Local offset applied while the book is hidden. The offset fades out as the book opens.")]
    [SerializeField] private Vector3 hiddenLocalOffset = new Vector3(0f, -0.08f, 0f);

    [Tooltip("Local axis used for the summon spin animation.")]
    [SerializeField] private Vector3 spinAxis = Vector3.up;

    [Tooltip("Total spin angle during the summon animation.")]
    [SerializeField] private float spinDegrees = 540f;

    [Header("Custom Pages")]
    [Tooltip("Progress value at which custom pages become visible. 0 = immediately, 1 = only when fully open.")]
    [Range(0f, 1f)]
    [SerializeField] private float customPagesVisibleFromProgress = 0.85f;

    [Header("Internal Book Animation")]
    [Tooltip("If enabled, the imported book Animator is sampled manually between closed and open normalized times.")]
    [SerializeField] private bool sampleBookAnimator = true;

    [Tooltip("Animator state name for the imported book opening animation.")]
    [SerializeField] private string openAnimationStateName = "Armature|ArmatureAction";

    [Tooltip("Animator layer index used for the imported book animation.")]
    [SerializeField] private int animatorLayer = 0;

    [Tooltip("Normalized time for the closed book pose in the imported animation.")]
    [Range(0f, 1f)]
    [SerializeField] private float closedNormalizedTime = 0f;

    [Tooltip("Normalized time for the open book pose in the imported animation. For the current asset, frame 15 is approximately 0.084.")]
    [Range(0f, 1f)]
    [SerializeField] private float openNormalizedTime = 0.084f;

    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private Vector3 initialLocalScale;
    private bool initialized;

    /// <summary>
    /// Caches the initial visual transform and hides the book at startup.
    /// </summary>
    private void Awake()
    {
        InitializeIfNeeded();
        ApplyProgress(0f);
        SetModelVisible(false);
        SetCustomPagesVisible(false);
    }

    /// <summary>
    /// Applies the current appearance progress.
    /// </summary>
    /// <param name="progress">Appearance progress from 0 to 1.</param>
    public void ApplyProgress(float progress)
    {
        InitializeIfNeeded();

        progress = Mathf.Clamp01(progress);

        if (progress > 0.001f)
            SetModelVisible(true);

        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

        ApplyTransform(easedProgress);
        SampleInternalAnimation(progress);
        UpdateCustomPagesVisibility(progress);
    }

    /// <summary>
    /// Shows or hides the imported book model.
    /// </summary>
    /// <param name="visible">True to show the model root.</param>
    public void SetModelVisible(bool visible)
    {
        if (modelRoot != null && modelRoot.activeSelf != visible)
            modelRoot.SetActive(visible);

        if (!visible)
            SetCustomPagesVisible(false);
    }

    /// <summary>
    /// Caches transform values if they have not been cached yet.
    /// </summary>
    private void InitializeIfNeeded()
    {
        if (initialized)
            return;

        if (visualRoot == null)
            visualRoot = transform;

        initialLocalPosition = visualRoot.localPosition;
        initialLocalRotation = visualRoot.localRotation;
        initialLocalScale = visualRoot.localScale;

        if (bookAnimator != null)
            bookAnimator.speed = 0f;

        initialized = true;
    }

    /// <summary>
    /// Applies scale, spin, and local offset to the visual root.
    /// </summary>
    /// <param name="easedProgress">Smoothed appearance progress from 0 to 1.</param>
    private void ApplyTransform(float easedProgress)
    {
        if (visualRoot == null)
            return;

        Vector3 safeSpinAxis = spinAxis.sqrMagnitude > 0.0001f
            ? spinAxis.normalized
            : Vector3.up;

        float spinAngle = spinDegrees * (1f - easedProgress);

        visualRoot.localPosition =
            initialLocalPosition +
            hiddenLocalOffset * (1f - easedProgress);

        visualRoot.localRotation =
            initialLocalRotation *
            Quaternion.AngleAxis(spinAngle, safeSpinAxis);

        visualRoot.localScale =
            initialLocalScale * easedProgress;
    }

    /// <summary>
    /// Samples the imported book animation using the current appearance progress.
    /// </summary>
    /// <param name="progress">Appearance progress from 0 to 1.</param>
    private void SampleInternalAnimation(float progress)
    {
        if (!sampleBookAnimator || bookAnimator == null)
            return;

        if (string.IsNullOrWhiteSpace(openAnimationStateName))
            return;

        float normalizedTime = Mathf.Lerp(
            closedNormalizedTime,
            openNormalizedTime,
            progress);

        bookAnimator.Play(openAnimationStateName, animatorLayer, normalizedTime);
        bookAnimator.Update(0f);
    }

    /// <summary>
    /// Updates custom page visibility so pages appear only near the end of the summon animation.
    /// </summary>
    /// <param name="progress">Appearance progress from 0 to 1.</param>
    private void UpdateCustomPagesVisibility(float progress)
    {
        bool visible = progress >= customPagesVisibleFromProgress;
        SetCustomPagesVisible(visible);
    }

    /// <summary>
    /// Shows or hides custom page geometry and content anchors.
    /// </summary>
    /// <param name="visible">True to show custom pages.</param>
    private void SetCustomPagesVisible(bool visible)
    {
        if (customPagesRoot != null && customPagesRoot.activeSelf != visible)
            customPagesRoot.SetActive(visible);
    }
}