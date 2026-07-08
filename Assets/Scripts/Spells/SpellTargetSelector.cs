using UnityEngine;

/// <summary>
/// Selects spell targets using a wide gaze cast from the player's view.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpellTargetSelector : MonoBehaviour
{
    [Header("Gaze Cast")]
    [SerializeField] private Transform gazeOrigin;
    [SerializeField] private float maxDistance = 20f;
    [SerializeField] private float sphereRadius = 0.35f;
    [SerializeField] private LayerMask targetLayers = ~0;
    [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;

    [Header("Selection")]
    [SerializeField] private float selectionTimeout = 10f;

    private ISpellTarget currentTarget;
    private MonoBehaviour currentTargetBehaviour;
    private float lastSeenCurrentTargetTime;

    public ISpellTarget CurrentTarget => currentTarget;

    public bool HasTarget => currentTarget != null && currentTargetBehaviour != null && currentTarget.IsValidTarget;

    /// <summary>
    /// Tries to get the currently selected target.
    /// </summary>
    /// <param name="target">The currently selected target.</param>
    /// <returns>True if a valid target is currently selected.</returns>
    public bool TryGetCurrentTarget(out ISpellTarget target)
    {
        if (HasTarget)
        {
            target = currentTarget;
            return true;
        }

        target = null;
        return false;
    }

    /// <summary>
    /// Updates gaze selection and clears invalid or expired targets.
    /// </summary>
    private void Update()
    {
        UpdateSelectionFromGaze();
        ClearInvalidOrExpiredTarget();
    }

    /// <summary>
    /// Performs a wide gaze cast and selects the first valid target hit.
    /// </summary>
    private void UpdateSelectionFromGaze()
    {
        if (gazeOrigin == null)
            return;

        Ray ray = new Ray(gazeOrigin.position, gazeOrigin.forward);

        if (!Physics.SphereCast(
                ray,
                sphereRadius,
                out RaycastHit hit,
                maxDistance,
                targetLayers,
                triggerInteraction))
        {
            return;
        }

        ISpellTarget hitTarget = FindTarget(hit.collider);

        if (hitTarget == null || !hitTarget.IsValidTarget)
            return;

        if (ReferenceEquals(hitTarget, currentTarget))
        {
            lastSeenCurrentTargetTime = Time.time;
            return;
        }

        SelectTarget(hitTarget);
    }

    /// <summary>
    /// Finds a spell target on the hit collider or its parent hierarchy.
    /// </summary>
    /// <param name="collider">The collider hit by the gaze cast.</param>
    /// <returns>The found spell target, or null if no target exists on the object hierarchy.</returns>
    private static ISpellTarget FindTarget(Collider collider)
    {
        if (collider == null)
            return null;

        return collider.GetComponentInParent<ISpellTarget>();
    }

    /// <summary>
    /// Selects a new spell target and unselects the previous one.
    /// </summary>
    /// <param name="target">The target to select.</param>
    private void SelectTarget(ISpellTarget target)
    {
        if (currentTarget != null)
            currentTarget.SetSelected(false);

        currentTarget = target;
        currentTargetBehaviour = target as MonoBehaviour;
        lastSeenCurrentTargetTime = Time.time;

        currentTarget.SetSelected(true);
    }

    /// <summary>
    /// Clears the selected target if it becomes invalid, disabled, destroyed, or stale.
    /// </summary>
    private void ClearInvalidOrExpiredTarget()
    {
        if (currentTarget == null)
            return;

        if (currentTargetBehaviour == null)
        {
            ClearSelection();
            return;
        }

        if (!currentTarget.IsValidTarget)
        {
            ClearSelection();
            return;
        }

        if (Time.time - lastSeenCurrentTargetTime > selectionTimeout)
            ClearSelection();
    }

    /// <summary>
    /// Clears the current selection and hides its indicator.
    /// </summary>
    public void ClearSelection()
    {
        if (currentTarget != null)
            currentTarget.SetSelected(false);

        currentTarget = null;
        currentTargetBehaviour = null;
        lastSeenCurrentTargetTime = 0f;
    }

    /// <summary>
    /// Draws the wide gaze cast volume in the Scene view for tuning.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (gazeOrigin == null)
            return;

        Vector3 origin = gazeOrigin.position;
        Vector3 direction = gazeOrigin.forward;

        Gizmos.DrawRay(origin, direction * maxDistance);

        const int sphereCount = 8;

        for (int i = 1; i <= sphereCount; i++)
        {
            float t = i / (float)sphereCount;
            Vector3 sphereCenter = origin + direction * (maxDistance * t);
            Gizmos.DrawWireSphere(sphereCenter, sphereRadius);
        }
    }
}