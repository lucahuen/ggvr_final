using UnityEngine;

/// <summary>
/// Basic spell target component for enemies, obstacles, or other selectable objects.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpellTarget : MonoBehaviour, ISpellTarget
{
    [Header("Identity")]
    [SerializeField] private int objectId = -1;
    [SerializeField] private Vector2Int gridCell = new Vector2Int(-1, -1);

    [Header("Target Points")]
    [SerializeField] private Transform aimPoint;
    [SerializeField] private Transform tileEffectPoint;

    [Header("Selection Visual")]
    [SerializeField] private GameObject selectionIndicator;

    [Header("State")]
    [SerializeField] private bool isValidTarget = true;

    public int ObjectId => objectId;
    public Vector2Int GridCell => gridCell;
    public bool IsValidTarget => isValidTarget && isActiveAndEnabled && gameObject.activeInHierarchy;

    /// <summary>
    /// Gets the point used by projectile spells.
    /// </summary>
    /// <returns>The aim point position, or this object's position if no aim point is assigned.</returns>
    public Vector3 GetAimPoint()
    {
        return aimPoint != null ? aimPoint.position : transform.position;
    }

    /// <summary>
    /// Gets the point used by tile-based spell effects.
    /// </summary>
    /// <returns>The tile effect point position, or this object's position if no tile point is assigned.</returns>
    public Vector3 GetTileEffectPoint()
    {
        return tileEffectPoint != null ? tileEffectPoint.position : transform.position;
    }

    /// <summary>
    /// Updates the target selection indicator.
    /// </summary>
    /// <param name="selected">True to show the indicator; false to hide it.</param>
    public void SetSelected(bool selected)
    {
        if (selectionIndicator != null)
            selectionIndicator.SetActive(selected && IsValidTarget);
    }

    /// <summary>
    /// Marks this object as no longer targetable.
    /// </summary>
    public void Invalidate()
    {
        isValidTarget = false;
        SetSelected(false);
    }

    /// <summary>
    /// Marks this object as targetable again.
    /// </summary>
    public void Validate()
    {
        isValidTarget = true;
    }

    /// <summary>
    /// Hides the selection indicator when the target is disabled.
    /// </summary>
    private void OnDisable()
    {
        SetSelected(false);
    }

    /// <summary>
    /// Hides the selection indicator when the target is destroyed.
    /// </summary>
    private void OnDestroy()
    {
        SetSelected(false);
    }
}