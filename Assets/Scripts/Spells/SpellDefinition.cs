using UnityEngine;

/// <summary>
/// Configurable data for one spell.
/// </summary>
[CreateAssetMenu(
    fileName = "SpellDefinition",
    menuName = "GGVR/Spells/Spell Definition")]
public sealed class SpellDefinition : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private SpellType spellType;
    [SerializeField] private ElementType element;
    [SerializeField] private SpellCastMode castMode;

    [Header("Gameplay")]
    [Min(0f)]
    [SerializeField] private float baseDamage = 5f;

    [Header("VFX")]
    [SerializeField] private GameObject spellPrefab;
    [SerializeField] private GameObject impactVfxPrefab;

    [Min(0.01f)]
    [SerializeField] private float effectSimulationSpeed = 1f;

    [Header("Timing")]
    [Min(0f)]
    [SerializeField] private float releaseDelay = 0.15f;

    [Min(0f)]
    [SerializeField] private float cooldown = 1.0f;

    [Min(0.01f)]
    [SerializeField] private float effectLifetime = 3.0f;

    [Header("Feedback")]
    [Min(0f)]
    [SerializeField] private float impactFeedbackDelay = 0f;

    [Header("Projectile")]
    [Min(0f)]
    [SerializeField] private float projectileSpeed = 8.0f;

    [SerializeField] private LayerMask projectileHitLayers = ~0;

    [Min(0.01f)]
    [SerializeField] private float projectileHitRadius = 0.25f;

    [SerializeField] private bool projectileVisualFollowsHitProxy;

    [Header("Spawn Transform Adjustments")]
    [SerializeField] private Vector3 spawnPositionOffset = Vector3.zero;
    [SerializeField] private Vector3 spawnEulerOffset = Vector3.zero;
    [SerializeField] private Vector3 spawnScale = Vector3.one;

    [Min(0.01f)]
    [SerializeField] private float particleSpatialScale = 1f;

    [SerializeField] private ParticleSpatialScaleMode particleSpatialScaleMode =
        ParticleSpatialScaleMode.ParticleProperties;

    public SpellType SpellType => spellType;
    public ElementType Element => element;
    public SpellCastMode CastMode => castMode;
    public float BaseDamage => baseDamage;
    public GameObject SpellPrefab => spellPrefab;
    public GameObject ImpactVfxPrefab => impactVfxPrefab;
    public float EffectSimulationSpeed => effectSimulationSpeed;
    public float ReleaseDelay => releaseDelay;
    public float Cooldown => cooldown;
    public float EffectLifetime => effectLifetime;
    public float ImpactFeedbackDelay => impactFeedbackDelay;
    public float ProjectileSpeed => projectileSpeed;
    public LayerMask ProjectileHitLayers => projectileHitLayers;
    public float ProjectileHitRadius => projectileHitRadius;
    public bool ProjectileVisualFollowsHitProxy => projectileVisualFollowsHitProxy;
    public Vector3 SpawnPositionOffset => spawnPositionOffset;
    public Vector3 SpawnEulerOffset => spawnEulerOffset;
    public Vector3 SpawnScale => spawnScale;
    public float ParticleSpatialScale => particleSpatialScale;
    public ParticleSpatialScaleMode ParticleSpatialScaleMode => particleSpatialScaleMode;
}

public enum ParticleSpatialScaleMode
{
    ParticleProperties = 0,
    Hierarchy = 1
}
