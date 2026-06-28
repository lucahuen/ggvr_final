using UnityEngine;

/// <summary>
/// Common interface for objects that can visually react to spell impacts.
/// </summary>
public interface ISpellImpactReceiver
{
    /// <summary>
    /// Handles a spell impact on this object.
    /// </summary>
    /// <param name="spellType">The spell type that caused the impact.</param>
    /// <param name="impactPoint">The world-space impact point.</param>
    void ReceiveSpellImpact(SpellType spellType, Vector3 impactPoint);
}