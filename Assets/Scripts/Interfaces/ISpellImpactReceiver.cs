using UnityEngine;

/// <summary>
/// Immutable gameplay data produced when a spell reaches a target.
/// </summary>
public readonly struct SpellImpact
{
    public SpellImpact(
        SpellType spellType,
        ElementType element,
        float baseDamage,
        Vector3 point,
        GameObject source = null)
    {
        SpellType = spellType;
        Element = element;
        BaseDamage = Mathf.Max(0f, baseDamage);
        Point = point;
        Source = source;
    }

    public SpellType SpellType { get; }
    public ElementType Element { get; }
    public float BaseDamage { get; }
    public Vector3 Point { get; }
    public GameObject Source { get; }
}

/// <summary>
/// Dispatches one impact to every receiver on the hit hierarchy.
/// </summary>
public static class SpellImpactDispatcher
{
    public static void Dispatch(Component hitComponent, SpellImpact impact)
    {
        if (hitComponent == null)
            return;

        MonoBehaviour[] behaviours =
            hitComponent.GetComponentsInParent<MonoBehaviour>(includeInactive: true);

        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] is ISpellImpactReceiver receiver)
                receiver.ReceiveSpellImpact(impact);
        }
    }
}

/// <summary>
/// Common interface for gameplay and presentation reactions to spell impacts.
/// </summary>
public interface ISpellImpactReceiver
{
    /// <summary>
    /// Handles a spell impact on this object.
    /// </summary>
    /// <param name="impact">Complete immutable spell impact data.</param>
    void ReceiveSpellImpact(SpellImpact impact);
}
