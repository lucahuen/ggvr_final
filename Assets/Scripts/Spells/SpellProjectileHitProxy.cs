using UnityEngine;

/// <summary>
/// Invisible gameplay projectile that follows a direction and detects spell impacts.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpellProjectileHitProxy : MonoBehaviour
{
    private Vector3 direction;
    private float speed;
    private float hitRadius;
    private float destroyTime;
    private LayerMask hitLayers;
    private GameObject linkedVisualObject;
    private GameObject impactVfxPrefab;
    private bool visualFollowsProxy;
    private bool initialized;
    private SpellType spellType;
    private ElementType element;
    private float baseDamage;

    /// <summary>
    /// Initializes the projectile hit proxy.
    /// </summary>
    /// <param name="moveDirection">The world-space direction in which the proxy moves.</param>
    /// <param name="moveSpeed">The movement speed in meters per second.</param>
    /// <param name="radius">The sphere cast radius used for impact detection.</param>
    /// <param name="maxLifetime">The maximum lifetime in seconds.</param>
    /// <param name="collisionLayers">The layers this proxy can hit.</param>
    /// <param name="visualObject">The visual spell object destroyed on impact.</param>
    /// <param name="impactPrefab">The optional impact VFX spawned on hit.</param>
    public void Initialize(
        SpellType sourceSpellType,
        ElementType sourceElement,
        float sourceBaseDamage,
        Vector3 moveDirection,
        float moveSpeed,
        float radius,
        float maxLifetime,
        LayerMask collisionLayers,
        GameObject visualObject,
        GameObject impactPrefab,
        bool shouldVisualFollowProxy)
    {
        spellType = sourceSpellType;
        element = sourceElement;
        baseDamage = Mathf.Max(0f, sourceBaseDamage);
        direction = moveDirection.normalized;
        speed = moveSpeed;
        hitRadius = radius;
        hitLayers = collisionLayers;
        linkedVisualObject = visualObject;
        impactVfxPrefab = impactPrefab;
        visualFollowsProxy = shouldVisualFollowProxy;
        initialized = true;

        destroyTime = maxLifetime > 0f
            ? Time.time + maxLifetime
            : float.PositiveInfinity;
    }

    /// <summary>
    /// Moves the proxy and checks for swept sphere impacts.
    /// </summary>
    private void Update()
    {
        if (!initialized)
            return;

        if (Time.time >= destroyTime)
        {
            Destroy(gameObject);
            return;
        }

        float distance = speed * Time.deltaTime;

        if (distance <= 0f)
            return;

        Ray ray = new Ray(transform.position, direction);

        if (Physics.SphereCast(
                ray,
                hitRadius,
                out RaycastHit hit,
                distance,
                hitLayers,
                QueryTriggerInteraction.Ignore))
        {
            HandleImpact(hit);
            return;
        }

        transform.position += direction * distance;

        if (visualFollowsProxy && linkedVisualObject != null)
            linkedVisualObject.transform.position = transform.position;
    }

    /// <summary>
    /// Handles a successful projectile impact.
    /// </summary>
    /// <param name="hit">The physics hit data.</param>
    private void HandleImpact(RaycastHit hit)
    {
        NotifyImpactReceiver(hit.collider, hit.point);
        SpawnImpactVfx(hit.point);

        if (linkedVisualObject != null)
            Destroy(linkedVisualObject);

        Destroy(gameObject);
    }

    /// <summary>
    /// Notifies an impact receiver on the hit object hierarchy.
    /// </summary>
    /// <param name="hitCollider">The collider hit by the projectile.</param>
    /// <param name="impactPoint">The world-space impact point.</param>
    private void NotifyImpactReceiver(Collider hitCollider, Vector3 impactPoint)
    {
        if (hitCollider == null)
            return;

        SpellImpact impact = new SpellImpact(
            spellType,
            element,
            baseDamage,
            impactPoint,
            gameObject);

        SpellImpactDispatcher.Dispatch(hitCollider, impact);
    }

    /// <summary>
    /// Spawns the optional impact VFX.
    /// </summary>
    /// <param name="impactPoint">The world-space position where the impact VFX should appear.</param>
    private void SpawnImpactVfx(Vector3 impactPoint)
    {
        if (impactVfxPrefab == null)
            return;

        Quaternion impactRotation = Quaternion.LookRotation(-direction, Vector3.up);
        Instantiate(impactVfxPrefab, impactPoint, impactRotation);
    }

    /// <summary>
    /// Draws the proxy hit radius in the Scene view.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}
