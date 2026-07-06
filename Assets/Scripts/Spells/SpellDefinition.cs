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
    [SerializeField] private SpellCastMode castMode;

    [Header("VFX")]
    [SerializeField] private GameObject spellPrefab;
    [SerializeField] private GameObject impactVfxPrefab;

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

    [Header("Spawn Transform Adjustments")]
    [SerializeField] private Vector3 spawnPositionOffset = Vector3.zero;
    [SerializeField] private Vector3 spawnEulerOffset = Vector3.zero;

    public SpellType SpellType => spellType;
    public SpellCastMode CastMode => castMode;
    public GameObject SpellPrefab => spellPrefab;
    public GameObject ImpactVfxPrefab => impactVfxPrefab;
    public float ReleaseDelay => releaseDelay;
    public float Cooldown => cooldown;
    public float EffectLifetime => effectLifetime;
    public float ImpactFeedbackDelay => impactFeedbackDelay;
    public float ProjectileSpeed => projectileSpeed;
    public LayerMask ProjectileHitLayers => projectileHitLayers;
    public float ProjectileHitRadius => projectileHitRadius;
    public Vector3 SpawnPositionOffset => spawnPositionOffset;
    public Vector3 SpawnEulerOffset => spawnEulerOffset;
}