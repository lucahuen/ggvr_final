using UnityEngine;

/// <summary>
/// Common interface for objects that can be selected as spell targets.
/// </summary>
public interface ISpellTarget
{
    int ObjectId { get; }
    Vector2Int GridCell { get; }
    bool IsValidTarget { get; }

    /// <summary>
    /// Gets the world-space point used by projectile spells.
    /// </summary>
    /// <returns>The point that projectiles should aim at.</returns>
    Vector3 GetAimPoint();

    /// <summary>
    /// Gets the world-space point used by tile-based spell effects.
    /// </summary>
    /// <returns>The point where tile effects should be spawned.</returns>
    Vector3 GetTileEffectPoint();

    /// <summary>
    /// Updates the visual selected state of this target.
    /// </summary>
    /// <param name="selected">True if this target is currently selected.</param>
    void SetSelected(bool selected);
}