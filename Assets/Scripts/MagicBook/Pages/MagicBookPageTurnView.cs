using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Plays the decorative magic book page-turn animation and displays temporary front/back page content.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookPageTurnView : MonoBehaviour
{
    [Header("Right Page Turn")]
    [Tooltip("Pivot for turning the right page. Place it on the book spine and align its local Z axis with the spine.")]
    [SerializeField] private Transform rightTurnPivot;

    [Tooltip("Root object for the right turning page mesh and its front/back content anchors.")]
    [SerializeField] private GameObject rightTurningPageRoot;

    [Tooltip("Front-side content anchor for the right turning page. Used during next-page turns.")]
    [SerializeField] private Transform rightFrontContentAnchor;

    [Tooltip("Back-side content anchor for the right turning page. Used to show the next left page on the reverse side.")]
    [SerializeField] private Transform rightBackContentAnchor;

    [Tooltip("Local Euler rotation applied to the right turn pivot during the page turn. For this book, Z is usually the correct axis.")]
    [SerializeField] private Vector3 rightTurnEuler = new Vector3(0f, 0f, -105f);

    [Header("Left Page Turn")]
    [Tooltip("Pivot for turning the left page. Place it on the book spine and align its local Z axis with the spine.")]
    [SerializeField] private Transform leftTurnPivot;

    [Tooltip("Root object for the left turning page mesh and its front/back content anchors.")]
    [SerializeField] private GameObject leftTurningPageRoot;

    [Tooltip("Front-side content anchor for the left turning page. Used during previous-page turns.")]
    [SerializeField] private Transform leftFrontContentAnchor;

    [Tooltip("Back-side content anchor for the left turning page. Used to show the previous right page on the reverse side.")]
    [SerializeField] private Transform leftBackContentAnchor;

    [Tooltip("Local Euler rotation applied to the left turn pivot during the page turn. Should usually mirror Right Turn Euler.")]
    [SerializeField] private Vector3 leftTurnEuler = new Vector3(0f, 0f, 105f);

    [Header("Timing")]
    [Tooltip("Duration in seconds for one page turn animation.")]
    [Min(0.01f)]
    [SerializeField] private float turnDuration = 0.45f;

    [Tooltip("Optional curve controlling page turn progress over time.")]
    [SerializeField] private AnimationCurve turnCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    [Header("Spawn Adjustment")]
    [Tooltip("Local offset applied to front-side turning page content after it is spawned.")]
    [SerializeField] private Vector3 frontContentLocalOffset = new Vector3(0f, 0.002f, 0f);

    [Tooltip("Local offset applied to back-side turning page content after it is spawned.")]
    [SerializeField] private Vector3 backContentLocalOffset = new Vector3(0f, 0.002f, 0f);

    private Quaternion rightInitialLocalRotation;
    private Quaternion leftInitialLocalRotation;
    private Coroutine turnCoroutine;
    private bool isTurning;

    public bool IsTurning => isTurning;
    public float TurnDuration => turnDuration;

    /// <summary>
    /// Caches initial pivot rotations and hides temporary turning pages.
    /// </summary>
    private void Awake()
    {
        if (rightTurnPivot != null)
            rightInitialLocalRotation = rightTurnPivot.localRotation;

        if (leftTurnPivot != null)
            leftInitialLocalRotation = leftTurnPivot.localRotation;

        HideTurningPage(MagicBookPageTurnDirection.Next);
        HideTurningPage(MagicBookPageTurnDirection.Previous);
    }

    /// <summary>
    /// Starts a page-turn animation if no page turn is currently active.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <param name="frontContentPrefab">Content shown on the visible side of the turning page at the start.</param>
    /// <param name="backContentPrefab">Content shown on the back side of the turning page.</param>
    /// <param name="onCompleted">Callback invoked after the turn finishes.</param>
    /// <returns>True if the turn animation was started.</returns>
    public bool TryStartTurn(
        MagicBookPageTurnDirection direction,
        GameObject frontContentPrefab,
        GameObject backContentPrefab,
        Action onCompleted)
    {
        if (isTurning)
            return false;

        Transform pivot = GetPivot(direction);

        if (pivot == null)
            return false;

        turnCoroutine = StartCoroutine(
            TurnRoutine(direction, frontContentPrefab, backContentPrefab, onCompleted));

        return true;
    }

    /// <summary>
    /// Runs the page turn animation.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <param name="frontContentPrefab">Content shown on the front side of the turning page.</param>
    /// <param name="backContentPrefab">Content shown on the back side of the turning page.</param>
    /// <param name="onCompleted">Callback invoked after the turn finishes.</param>
    /// <returns>Coroutine enumerator.</returns>
    private IEnumerator TurnRoutine(
        MagicBookPageTurnDirection direction,
        GameObject frontContentPrefab,
        GameObject backContentPrefab,
        Action onCompleted)
    {
        isTurning = true;

        Transform pivot = GetPivot(direction);
        Quaternion initialRotation = GetInitialRotation(direction);
        Vector3 turnEuler = GetTurnEuler(direction);

        PrepareTurningPage(direction, frontContentPrefab, backContentPrefab);

        float elapsed = 0f;

        while (elapsed < turnDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / turnDuration);
            float curvedT = turnCurve != null ? turnCurve.Evaluate(t) : t;

            pivot.localRotation =
                initialRotation *
                Quaternion.Euler(turnEuler * curvedT);

            yield return null;
        }

        pivot.localRotation = initialRotation * Quaternion.Euler(turnEuler);

        onCompleted?.Invoke();

        HideTurningPage(direction);
        ResetPivot(direction);

        isTurning = false;
        turnCoroutine = null;
    }

    /// <summary>
    /// Shows the temporary turning page and spawns its temporary front/back content.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <param name="frontContentPrefab">Content shown on the front side.</param>
    /// <param name="backContentPrefab">Content shown on the back side.</param>
    private void PrepareTurningPage(
        MagicBookPageTurnDirection direction,
        GameObject frontContentPrefab,
        GameObject backContentPrefab)
    {
        GameObject pageRoot = GetTurningPageRoot(direction);
        Transform frontAnchor = GetFrontContentAnchor(direction);
        Transform backAnchor = GetBackContentAnchor(direction);

        ResetPivot(direction);
        ClearAnchor(frontAnchor);
        ClearAnchor(backAnchor);

        SpawnContent(frontContentPrefab, frontAnchor, frontContentLocalOffset);
        SpawnContent(backContentPrefab, backAnchor, backContentLocalOffset);

        if (pageRoot != null)
            pageRoot.SetActive(true);
    }

    /// <summary>
    /// Hides one temporary turning page and clears its temporary content.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    private void HideTurningPage(MagicBookPageTurnDirection direction)
    {
        GameObject pageRoot = GetTurningPageRoot(direction);

        if (pageRoot != null)
            pageRoot.SetActive(false);

        ClearAnchor(GetFrontContentAnchor(direction));
        ClearAnchor(GetBackContentAnchor(direction));
        ResetPivot(direction);
    }

    /// <summary>
    /// Resets one turn pivot to its cached initial rotation.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    private void ResetPivot(MagicBookPageTurnDirection direction)
    {
        Transform pivot = GetPivot(direction);

        if (pivot == null)
            return;

        pivot.localRotation = GetInitialRotation(direction);
    }

    /// <summary>
    /// Instantiates content under a target anchor with a local offset.
    /// </summary>
    /// <param name="contentPrefab">The content prefab to instantiate.</param>
    /// <param name="anchor">The anchor that receives the prefab.</param>
    /// <param name="localOffset">The local offset applied relative to the anchor.</param>
    private void SpawnContent(
        GameObject contentPrefab,
        Transform anchor,
        Vector3 localOffset)
    {
        if (contentPrefab == null || anchor == null)
            return;

        GameObject instance = Instantiate(contentPrefab, anchor);
        Transform instanceTransform = instance.transform;

        instanceTransform.localPosition = localOffset;
        instanceTransform.localRotation = Quaternion.identity;
        instanceTransform.localScale = Vector3.one;
    }

    /// <summary>
    /// Removes all children from a content anchor.
    /// </summary>
    /// <param name="anchor">The anchor to clear.</param>
    private static void ClearAnchor(Transform anchor)
    {
        if (anchor == null)
            return;

        for (int i = anchor.childCount - 1; i >= 0; i--)
            Destroy(anchor.GetChild(i).gameObject);
    }

    /// <summary>
    /// Gets the pivot for a page turn direction.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <returns>The matching turn pivot.</returns>
    private Transform GetPivot(MagicBookPageTurnDirection direction)
    {
        return direction == MagicBookPageTurnDirection.Next
            ? rightTurnPivot
            : leftTurnPivot;
    }

    /// <summary>
    /// Gets the temporary page root for a page turn direction.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <returns>The matching temporary page root.</returns>
    private GameObject GetTurningPageRoot(MagicBookPageTurnDirection direction)
    {
        return direction == MagicBookPageTurnDirection.Next
            ? rightTurningPageRoot
            : leftTurningPageRoot;
    }

    /// <summary>
    /// Gets the front content anchor for a page turn direction.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <returns>The matching front content anchor.</returns>
    private Transform GetFrontContentAnchor(MagicBookPageTurnDirection direction)
    {
        return direction == MagicBookPageTurnDirection.Next
            ? rightFrontContentAnchor
            : leftFrontContentAnchor;
    }

    /// <summary>
    /// Gets the back content anchor for a page turn direction.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <returns>The matching back content anchor.</returns>
    private Transform GetBackContentAnchor(MagicBookPageTurnDirection direction)
    {
        return direction == MagicBookPageTurnDirection.Next
            ? rightBackContentAnchor
            : leftBackContentAnchor;
    }

    /// <summary>
    /// Gets the initial pivot rotation for a page turn direction.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <returns>The cached initial pivot rotation.</returns>
    private Quaternion GetInitialRotation(MagicBookPageTurnDirection direction)
    {
        return direction == MagicBookPageTurnDirection.Next
            ? rightInitialLocalRotation
            : leftInitialLocalRotation;
    }

    /// <summary>
    /// Gets the configured turn rotation for a page turn direction.
    /// </summary>
    /// <param name="direction">The page turn direction.</param>
    /// <returns>The configured local turn rotation.</returns>
    private Vector3 GetTurnEuler(MagicBookPageTurnDirection direction)
    {
        return direction == MagicBookPageTurnDirection.Next
            ? rightTurnEuler
            : leftTurnEuler;
    }
}