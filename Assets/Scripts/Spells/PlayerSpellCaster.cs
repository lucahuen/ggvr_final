using System.Collections;
using UnityEngine;

/// <summary>
/// Casts configured spells from the player's tracked hand toward the currently selected spell target.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerSpellCaster : MonoBehaviour, ISpellCaster
{
    [Header("References")]
    [SerializeField] private SpellTargetSelector targetSelector;
    [SerializeField] private TrackedHandSpellSource handSource;

    [Header("Spell Data")]
    [SerializeField] private SpellDefinition[] spellDefinitions;

    [Header("Tile Effect Orientation")]
    [SerializeField] private Transform tileEffectForwardReference;

    private float nextAllowedCastTime;

    /// <summary>
    /// Attempts to cast an ice spell.
    /// </summary>
    public void CastIce()
    {
        TryCast(SpellType.Ice);
    }

    /// <summary>
    /// Attempts to cast a fireball spell.
    /// </summary>
    public void CastFireball()
    {
        TryCast(SpellType.Fireball);
    }

    /// <summary>
    /// Attempts to cast a lightning strike spell.
    /// </summary>
    public void CastLightningStrike()
    {
        TryCast(SpellType.LightningStrike);
    }

    /// <summary>
    /// Attempts to cast a spell by type.
    /// </summary>
    /// <param name="spellType">The spell type to cast.</param>
    /// <returns>True if the cast request was accepted.</returns>
    public bool TryCast(SpellType spellType)
    {
        if (Time.time < nextAllowedCastTime)
        {
            return false;
        }

        if (!TryGetSpellDefinition(spellType, out SpellDefinition definition))
        {
            Debug.LogWarning($"[PlayerSpellCaster] Missing SpellDefinition for {spellType}");
            return false;
        }

        if (definition.SpellPrefab == null)
        {
            Debug.LogWarning($"[PlayerSpellCaster] Spell prefab is missing for {spellType}");
            return false;
        }

        if (targetSelector == null || !targetSelector.TryGetCurrentTarget(out ISpellTarget target))
        {
            Debug.LogWarning($"[PlayerSpellCaster] Cannot cast {spellType}: no selected target.");
            return false;
        }

        nextAllowedCastTime = Time.time + definition.Cooldown;
        StartCoroutine(CastAfterDelay(definition, target));

        return true;
    }

    /// <summary>
    /// Delays the actual spell spawn if the spell definition requires it.
    /// </summary>
    /// <param name="definition">The spell configuration to cast.</param>
    /// <param name="target">The selected target at cast time.</param>
    /// <returns>Coroutine enumerator.</returns>
    private IEnumerator CastAfterDelay(SpellDefinition definition, ISpellTarget target)
    {
        if (definition.ReleaseDelay > 0f)
            yield return new WaitForSeconds(definition.ReleaseDelay);

        if (target == null || !target.IsValidTarget)
        {
            yield break;
        }

        switch (definition.CastMode)
        {
            case SpellCastMode.ProjectileFromHand:
                SpawnProjectileFromHand(definition, target);
                break;

            case SpellCastMode.TileEffectAtTarget:
                SpawnTileEffectAtTarget(definition, target);
                break;

            default:
                Debug.LogWarning($"[PlayerSpellCaster] Unsupported cast mode: {definition.CastMode}");
                break;
        }
    }

    /// <summary>
    /// Spawns a projectile visual effect from the tracked hand toward the target aim point.
    /// </summary>
    /// <param name="definition">The projectile spell configuration.</param>
    /// <param name="target">The target used for aiming.</param>
    private void SpawnProjectileFromHand(SpellDefinition definition, ISpellTarget target)
    {
        if (handSource == null || !handSource.TryGetSpellPose(out Pose handPose))
        {
            Debug.LogWarning($"[PlayerSpellCaster] Cannot spawn projectile: hand pose is unavailable.");
            return;
        }

        Vector3 aimPoint = target.GetAimPoint();
        Vector3 direction = aimPoint - handPose.position;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            Debug.LogWarning($"[PlayerSpellCaster] Cannot spawn projectile: aim direction is too small.");
            return;
        }

        direction.Normalize();

        Quaternion baseRotation = Quaternion.LookRotation(direction, Vector3.up);
        GameObject visualObject = SpawnSpellObject(definition, handPose.position, baseRotation);

        if (visualObject == null)
            return;

        SpawnProjectileHitProxy(definition, visualObject.transform.position, direction, visualObject);
    }

    /// <summary>
    /// Spawns a tile-based effect on the selected target's tile effect point.
    /// </summary>
    /// <param name="definition">The tile effect spell configuration.</param>
    /// <param name="target">The target that provides the tile effect point.</param>
    private void SpawnTileEffectAtTarget(SpellDefinition definition, ISpellTarget target)
    {
        Vector3 tilePoint = target.GetTileEffectPoint();
        Quaternion tileRotation = GetTileEffectRotation();

        SpawnSpellObject(definition, tilePoint, tileRotation);
        StartCoroutine(NotifyTargetImpactAfterDelay(definition, target, tilePoint));
    }

    /// <summary>
    /// Notifies the selected target about a tile spell impact after the configured feedback delay.
    /// </summary>
    /// <param name="definition">The spell configuration.</param>
    /// <param name="target">The selected target.</param>
    /// <param name="impactPoint">The world-space impact point.</param>
    /// <returns>Coroutine enumerator.</returns>
    private IEnumerator NotifyTargetImpactAfterDelay(
        SpellDefinition definition,
        ISpellTarget target,
        Vector3 impactPoint)
    {
        if (definition.ImpactFeedbackDelay > 0f)
            yield return new WaitForSeconds(definition.ImpactFeedbackDelay);

        if (target == null || !target.IsValidTarget)
            yield break;

        NotifyTargetImpact(target, definition.SpellType, impactPoint);
    }

    /// <summary>
    /// Notifies the selected target that a tile spell has impacted it.
    /// </summary>
    /// <param name="target">The selected spell target.</param>
    /// <param name="spellType">The spell type that caused the impact.</param>
    /// <param name="impactPoint">The world-space impact point.</param>
    private void NotifyTargetImpact(
        ISpellTarget target,
        SpellType spellType,
        Vector3 impactPoint)
    {
        if (target is not MonoBehaviour targetBehaviour)
            return;

        ISpellImpactReceiver receiver =
            targetBehaviour.GetComponentInParent<ISpellImpactReceiver>();

        receiver?.ReceiveSpellImpact(spellType, impactPoint);
    }

    /// <summary>
    /// Gets a horizontal rotation for tile effects based on the player's current view direction.
    /// </summary>
    /// <returns>A yaw-only world-space rotation for tile-based spell effects.</returns>
    private Quaternion GetTileEffectRotation()
    {
        Transform reference = tileEffectForwardReference != null
            ? tileEffectForwardReference
            : transform;

        Vector3 forward = reference.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude <= 0.0001f)
            return Quaternion.identity;

        return Quaternion.LookRotation(forward.normalized, Vector3.up);
    }

    /// <summary>
    /// Instantiates a spell object with definition offsets, rotation, and lifetime.
    /// </summary>
    /// <param name="definition">The spell configuration.</param>
    /// <param name="basePosition">The base world-space spawn position.</param>
    /// <param name="baseRotation">The base world-space spawn rotation.</param>
    /// <returns>The spawned spell object.</returns>
    private GameObject SpawnSpellObject(
        SpellDefinition definition,
        Vector3 basePosition,
        Quaternion baseRotation)
    {
        Vector3 finalPosition =
            basePosition + baseRotation * definition.SpawnPositionOffset;

        Quaternion finalRotation =
            baseRotation * Quaternion.Euler(definition.SpawnEulerOffset);

        GameObject spellObject = Instantiate(
            definition.SpellPrefab,
            finalPosition,
            finalRotation);

        if (definition.EffectLifetime > 0f)
            Destroy(spellObject, definition.EffectLifetime);

        return spellObject;
    }

    /// <summary>
    /// Finds a spell definition by spell type.
    /// </summary>
    /// <param name="spellType">The spell type to find.</param>
    /// <param name="definition">The found spell definition.</param>
    /// <returns>True if a matching definition was found.</returns>
    private bool TryGetSpellDefinition(
        SpellType spellType,
        out SpellDefinition definition)
    {
        if (spellDefinitions != null)
        {
            foreach (SpellDefinition candidate in spellDefinitions)
            {
                if (candidate == null || candidate.SpellType != spellType)
                    continue;

                definition = candidate;
                return true;
            }
        }

        definition = null;
        return false;
    }

    /// <summary>
    /// Spawns an invisible hit proxy for a projectile spell.
    /// </summary>
    /// <param name="definition">The projectile spell configuration.</param>
    /// <param name="startPosition">The world-space proxy start position.</param>
    /// <param name="direction">The world-space proxy movement direction.</param>
    /// <param name="visualObject">The linked visual spell object.</param>
    private void SpawnProjectileHitProxy(
        SpellDefinition definition,
        Vector3 startPosition,
        Vector3 direction,
        GameObject visualObject)
    {
        GameObject proxyObject = new GameObject($"{definition.SpellType}_HitProxy");
        proxyObject.transform.SetPositionAndRotation(
            startPosition,
            Quaternion.LookRotation(direction, Vector3.up));

        SpellProjectileHitProxy proxy =
            proxyObject.AddComponent<SpellProjectileHitProxy>();

        proxy.Initialize(
            definition.SpellType,
            direction,
            definition.ProjectileSpeed,
            definition.ProjectileHitRadius,
            definition.EffectLifetime,
            definition.ProjectileHitLayers,
            visualObject,
            definition.ImpactVfxPrefab);
    }
}