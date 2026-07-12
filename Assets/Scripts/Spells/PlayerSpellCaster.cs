using System;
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

    [Header("Selected Magic")]
    [SerializeField] private ElementType selectedMagicElement = ElementType.Fire;

    [Tooltip("Lower trigger (grip) on the left controller used to cycle elements.")]
    [SerializeField] private OVRInput.RawButton elementCycleButton = OVRInput.RawButton.LHandTrigger;

    [Header("Element Selection Feedback")]
    [SerializeField] private GameObject fireSelectionAura;
    [SerializeField] private GameObject waterSelectionAura;
    [SerializeField] private GameObject earthSelectionAura;
    [SerializeField] private GameObject airSelectionAura;
    [SerializeField] private Vector3 selectionAuraPalmOffset = new Vector3(0f, -0.025f, 0.07f);
    [SerializeField] private Vector3 selectionAuraEulerOffset = new Vector3(-90f, 0f, 0f);
    [SerializeField] private Vector3 waterSelectionPalmOffset = new Vector3(0f, -0.015f, 0f);
    [SerializeField] private Vector3 waterSelectionEulerOffset = new Vector3(90f, 0f, 0f);
    [SerializeField] private Vector3 fireSelectionPalmOffset = new Vector3(0f, -0.01f, 0.045f);
    [SerializeField] private Vector3 fireSelectionEulerOffset = Vector3.zero;
    [SerializeField] private Vector3 airSelectionPalmOffset =
        new Vector3(-0.0281f, -0.0368f, -0.1141f);
    [SerializeField] private float selectionAuraScale = 0.12f;
    [SerializeField] private float fireSelectionAuraScale = 0.1f;
    [SerializeField] private float waterSelectionAuraScale = 0.18f;
    [SerializeField] private float earthSelectionAuraScale = 0.12f;
    [SerializeField] private float airSelectionAuraScale = 0.055f;
    [SerializeField] private float selectionAuraDuration = 1f;
    [SerializeField] private float selectionAuraFadeDuration = 0.25f;
    [SerializeField] private float earthAuraStartTime = 2f;

    [Header("Tile Effect Orientation")]
    [SerializeField] private Transform tileEffectForwardReference;

    private float nextAllowedCastTime;
    private GameObject activeSelectionAura;
    private Coroutine selectionFeedbackRoutine;

    public ElementType SelectedMagicElement => selectedMagicElement;
    public event Action<ElementType> SelectedMagicElementChanged;

    private void Update()
    {
        if (OVRInput.GetDown(elementCycleButton, OVRInput.Controller.LTouch))
            SelectNextMagicElement();
    }

    /// <summary>
    /// Selects the next available elemental category, wrapping at the end of the enum.
    /// </summary>
    public void SelectNextMagicElement()
    {
        CycleSelectedMagicElement(1);
    }

    /// <summary>
    /// Selects the previous elemental category, wrapping at the start of the enum.
    /// </summary>
    public void SelectPreviousMagicElement()
    {
        CycleSelectedMagicElement(-1);
    }

    /// <summary>
    /// Changes the elemental category used by selected-spell casting.
    /// </summary>
    /// <param name="element">The elemental category to select.</param>
    public void SetSelectedMagicElement(ElementType element)
    {
        if (selectedMagicElement == element)
            return;

        selectedMagicElement = element;
        SelectedMagicElementChanged?.Invoke(selectedMagicElement);
        ShowSelectionFeedback(selectedMagicElement);
        Debug.Log($"[PlayerSpellCaster] Selected magic element: {selectedMagicElement}");
    }

    private void ShowSelectionFeedback(ElementType element)
    {
        GameObject prefab = element switch
        {
            ElementType.Fire => fireSelectionAura,
            ElementType.Water => waterSelectionAura,
            ElementType.Earth => earthSelectionAura,
            ElementType.Air => airSelectionAura,
            _ => null
        };

        if (prefab == null)
            return;

        if (selectionFeedbackRoutine != null)
            StopCoroutine(selectionFeedbackRoutine);

        if (activeSelectionAura != null)
            Destroy(activeSelectionAura);

        activeSelectionAura = element == ElementType.Water
            ? CreateWaterAura(prefab)
            : Instantiate(prefab);
        activeSelectionAura.transform.localScale = Vector3.one;
        PrepareSelectionParticles(activeSelectionAura, element);
        AuraVisualSnapshot snapshot = new AuraVisualSnapshot(activeSelectionAura);
        selectionFeedbackRoutine = StartCoroutine(
            AnimateSelectionFeedback(activeSelectionAura, snapshot));
    }

    private static GameObject CreateWaterAura(GameObject prefab)
    {
        GameObject root = new GameObject("Water Selection Ring");
        GameObject visual = new GameObject("Water Ring Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0f, -0.0821f, 0f);
        visual.transform.localRotation = Quaternion.identity;
        GameObject first = Instantiate(prefab, visual.transform);

        first.name = "WaterSpell";
        first.transform.SetLocalPositionAndRotation(
            Vector3.zero,
            Quaternion.identity);

        Transform circle = FindNamedChild(first.transform, "Circle");
        if (circle != null)
            ConfigureDoubleSidedCircle(circle);

        return root;
    }

    private static void ConfigureDoubleSidedCircle(Transform circle)
    {
        Renderer renderer = circle.GetComponent<Renderer>();
        if (renderer == null)
            return;

        Material[] materials = renderer.materials;
        for (int i = 0; i < materials.Length; i++)
        {
            Material material = materials[i];
            if (material == null)
                continue;

            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f);
            if (material.HasProperty("_CullMode"))
                material.SetFloat("_CullMode", 0f);
            if (material.HasProperty("_CullModeForward"))
                material.SetFloat("_CullModeForward", 0f);
            if (material.HasProperty("_BUILTIN_CullMode"))
                material.SetFloat("_BUILTIN_CullMode", 0f);
        }
    }

    private static Transform FindNamedChild(Transform root, string objectName)
    {
        Transform[] descendants = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            if (string.Equals(
                descendants[i].name,
                objectName,
                StringComparison.OrdinalIgnoreCase))
            {
                return descendants[i];
            }
        }

        return null;
    }

    private IEnumerator AnimateSelectionFeedback(
        GameObject aura,
        AuraVisualSnapshot snapshot)
    {
        float elapsed = 0f;
        float fadeDuration = Mathf.Max(0.01f, selectionAuraFadeDuration);

        while (aura != null && elapsed < fadeDuration)
        {
            UpdateSelectionAuraPose(aura.transform);
            elapsed += Time.unscaledDeltaTime;
            snapshot.Apply(Mathf.SmoothStep(0f, 1f, elapsed / fadeDuration));
            yield return null;
        }

        elapsed = 0f;
        float holdDuration = Mathf.Max(0f, selectionAuraDuration - 2f * fadeDuration);
        while (aura != null && elapsed < holdDuration)
        {
            UpdateSelectionAuraPose(aura.transform);
            elapsed += Time.unscaledDeltaTime;
            snapshot.Apply(1f);
            yield return null;
        }

        elapsed = 0f;
        while (aura != null && elapsed < fadeDuration)
        {
            UpdateSelectionAuraPose(aura.transform);
            elapsed += Time.unscaledDeltaTime;
            snapshot.Apply(Mathf.SmoothStep(1f, 0f, elapsed / fadeDuration));
            yield return null;
        }

        if (aura != null)
            Destroy(aura);

        if (activeSelectionAura == aura)
            activeSelectionAura = null;

        selectionFeedbackRoutine = null;
    }

    private void UpdateSelectionAuraPose(Transform aura)
    {
        if (handSource == null)
        {
            aura.gameObject.SetActive(false);
            return;
        }

        bool hasPose = selectedMagicElement == ElementType.Water
            ? handSource.TryGetBonePose(OVRSkeleton.BoneId.XRHand_Start, out Pose palmPose)
            : handSource.TryGetSpellPose(out palmPose);

        if (!hasPose)
        {
            aura.gameObject.SetActive(false);
            return;
        }

        if (!aura.gameObject.activeSelf)
            aura.gameObject.SetActive(true);

        Vector3 localOffset = selectedMagicElement switch
        {
            ElementType.Water => waterSelectionPalmOffset,
            ElementType.Fire => fireSelectionPalmOffset,
            ElementType.Air => airSelectionPalmOffset,
            _ => selectionAuraPalmOffset
        };
        Vector3 eulerOffset = selectedMagicElement switch
        {
            ElementType.Water => waterSelectionEulerOffset,
            ElementType.Fire => fireSelectionEulerOffset,
            _ => selectionAuraEulerOffset
        };

        Vector3 position = palmPose.position + palmPose.rotation * localOffset;
        Quaternion rotation = palmPose.rotation * Quaternion.Euler(eulerOffset);

        aura.SetPositionAndRotation(position, rotation);
    }

    private float GetSelectionAuraScale(ElementType element)
    {
        float elementScale = element switch
        {
            ElementType.Fire => fireSelectionAuraScale,
            ElementType.Water => waterSelectionAuraScale,
            ElementType.Earth => earthSelectionAuraScale,
            ElementType.Air => airSelectionAuraScale,
            _ => selectionAuraScale
        };

        return Mathf.Max(0.001f, elementScale);
    }

    private void PrepareSelectionParticles(GameObject aura, ElementType element)
    {
        ParticleSystem[] particles = aura.GetComponentsInChildren<ParticleSystem>(true);
        float previewTime = element switch
        {
            ElementType.Earth => earthAuraStartTime + 0.35f,
            ElementType.Water => 1.25f,
            _ => 0.75f
        };

        for (int i = 0; i < particles.Length; i++)
        {
            ParticleSystem.MainModule main = particles[i].main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ApplyParticlePropertyScale(
                particles[i],
                aura.transform,
                GetSelectionAuraScale(element));

            if (element == ElementType.Fire)
                ConfigureHandFireSystem(particles[i]);

            particles[i].Simulate(previewTime, false, true, true);
            particles[i].Play(false);
        }

        Animator[] animators = aura.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            animators[i].Play(0, 0, 0.5f);
            animators[i].Update(0f);
            animators[i].speed = 1f;
        }

        float visualScale = GetSelectionAuraScale(element);
        Renderer[] renderers = aura.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] is ParticleSystemRenderer)
                continue;

            renderers[i].transform.localPosition *= visualScale;
            renderers[i].transform.localScale *= visualScale;
        }
    }

    private static void ConfigureHandFireSystem(ParticleSystem system)
    {
        ParticleSystem.MainModule main = system.main;
        main.gravityModifierMultiplier = 0f;
        main.startSpeedMultiplier *= 0.08f;
        main.startSizeMultiplier *= 1.45f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.065f;
        shape.radiusThickness = 1f;
        shape.scale = new Vector3(1.25f, 0.7f, 1.4f);

        ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
        velocity.enabled = false;

        ParticleSystem.ForceOverLifetimeModule force = system.forceOverLifetime;
        force.enabled = false;

        ParticleSystem.InheritVelocityModule inheritVelocity = system.inheritVelocity;
        inheritVelocity.enabled = false;

        ParticleSystem.ExternalForcesModule externalForces = system.externalForces;
        externalForces.enabled = false;

        ParticleSystem.LimitVelocityOverLifetimeModule limitVelocity =
            system.limitVelocityOverLifetime;
        limitVelocity.enabled = false;

        ParticleSystem.NoiseModule noise = system.noise;
        if (noise.enabled)
        {
            noise.strengthMultiplier *= 0.2f;
            noise.frequency = Mathf.Max(noise.frequency, 0.6f);
        }

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTimeMultiplier *= 1.35f;
    }

    private sealed class AuraVisualSnapshot
    {
        private readonly ParticleSnapshot[] particleSnapshots;
        private readonly RendererSnapshot[] rendererSnapshots;
        private readonly Transform waterRingVisual;
        private readonly float waterAnimationStartTime;

        public AuraVisualSnapshot(GameObject aura)
        {
            ParticleSystem[] systems = aura.GetComponentsInChildren<ParticleSystem>(true);
            particleSnapshots = new ParticleSnapshot[systems.Length];
            for (int i = 0; i < systems.Length; i++)
                particleSnapshots[i] = new ParticleSnapshot(systems[i]);

            Renderer[] renderers = aura.GetComponentsInChildren<Renderer>(true);
            var meshSnapshots = new System.Collections.Generic.List<RendererSnapshot>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] is ParticleSystemRenderer)
                    continue;

                meshSnapshots.Add(new RendererSnapshot(renderers[i]));
            }

            rendererSnapshots = meshSnapshots.ToArray();

            waterRingVisual = FindNamedTransform(aura.transform, "Water Ring Visual");
            Animator waterAnimator = FindAnimatorUnder(aura.transform, "WaterSpell");

            if (waterAnimator != null)
            {
                int stateHash = waterAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash;
                waterAnimator.speed = 0f;
                waterAnimationStartTime = Time.unscaledTime;
                waterAnimator.Play(stateHash, 0, 0.68f);
                waterAnimator.Update(0f);
            }
        }

        public void Apply(float envelope)
        {
            envelope = Mathf.Clamp01(envelope);

            for (int i = 0; i < particleSnapshots.Length; i++)
                particleSnapshots[i].Apply(envelope, scaleGeometry: true);

            for (int i = 0; i < rendererSnapshots.Length; i++)
                rendererSnapshots[i].Apply(envelope, scaleGeometry: true);

            UpdateWaterAnimators();
        }

        private void UpdateWaterAnimators()
        {
            if (waterRingVisual == null)
                return;

            float age = Time.unscaledTime - waterAnimationStartTime;
            waterRingVisual.localRotation = Quaternion.AngleAxis(
                age * 70f,
                Vector3.up);
        }

        private static Animator FindAnimatorUnder(Transform root, string parentName)
        {
            Animator[] animators = root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                if (string.Equals(
                    animators[i].transform.name,
                    parentName,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return animators[i];
                }
            }

            return null;
        }

        private static Transform FindNamedTransform(Transform root, string objectName)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (string.Equals(
                    transforms[i].name,
                    objectName,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return transforms[i];
                }
            }

            return null;
        }
    }

    private sealed class ParticleSnapshot
    {
        private readonly ParticleSystem system;
        private ParticleSystem.Particle[] frame;
        private readonly System.Collections.Generic.Dictionary<uint, ParticleVisual> visuals =
            new System.Collections.Generic.Dictionary<uint, ParticleVisual>();

        public ParticleSnapshot(ParticleSystem particleSystem)
        {
            system = particleSystem;
            frame = new ParticleSystem.Particle[Mathf.Max(8, system.main.maxParticles)];
        }

        public void Apply(float envelope, bool scaleGeometry)
        {
            if (system == null)
                return;

            int count = system.GetParticles(frame);

            for (int i = 0; i < count; i++)
            {
                uint seed = frame[i].randomSeed;
                if (!visuals.TryGetValue(seed, out ParticleVisual visual))
                {
                    visual = new ParticleVisual(frame[i].startSize, frame[i].startColor);
                    visuals[seed] = visual;
                }

                frame[i].startSize = visual.Size * (scaleGeometry ? envelope : 1f);
                Color32 color = visual.Color;
                color.a = (byte)(color.a * envelope);
                frame[i].startColor = color;
            }

            system.SetParticles(frame, count);
        }

        private readonly struct ParticleVisual
        {
            public ParticleVisual(float size, Color32 color)
            {
                Size = size;
                Color = color;
            }

            public float Size { get; }
            public Color32 Color { get; }
        }
    }

    private sealed class RendererSnapshot
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private readonly Renderer renderer;
        private readonly Material material;
        private readonly Vector3 fullScale;
        private readonly Color color;
        private readonly int colorProperty;
        private readonly bool hasOpacity;
        private readonly float opacity;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public RendererSnapshot(Renderer source)
        {
            renderer = source;
            fullScale = source.transform.localScale;
            material = source.material;
            colorProperty = material != null && material.HasProperty(BaseColorId)
                ? BaseColorId
                : material != null && material.HasProperty(ColorId)
                    ? ColorId
                    : 0;
            color = colorProperty != 0 ? material.GetColor(colorProperty) : Color.white;
            hasOpacity = material != null && material.HasProperty(OpacityId);
            opacity = hasOpacity ? material.GetFloat(OpacityId) : 1f;
        }

        public void Apply(float envelope, bool scaleGeometry)
        {
            if (renderer == null)
                return;

            renderer.transform.localScale = fullScale * (scaleGeometry ? envelope : 1f);

            renderer.GetPropertyBlock(block);

            if (colorProperty != 0)
            {
                Color faded = color;
                faded.a *= envelope;
                block.SetColor(colorProperty, faded);
            }

            if (hasOpacity)
                block.SetFloat(OpacityId, opacity * envelope);

            renderer.SetPropertyBlock(block);
        }

    }

    /// <summary>
    /// Casts the first configured spell matching the selected elemental category.
    /// </summary>
    /// <returns>True if a matching spell accepted the cast request.</returns>
    public bool TryCastSelectedSpell()
    {
        if (spellDefinitions == null)
            return false;

        for (int i = 0; i < spellDefinitions.Length; i++)
        {
            SpellDefinition definition = spellDefinitions[i];

            if (definition != null && definition.Element == selectedMagicElement)
                return TryCast(definition.SpellType);
        }

        Debug.LogWarning(
            $"[PlayerSpellCaster] No spell is configured for {selectedMagicElement}.");
        return false;
    }

    /// <summary>
    /// Attempts to cast a fireball spell.
    /// </summary>
    public void CastFireball()
    {
        TryCast(SpellType.Fireball);
    }

    /// <summary>
    /// Casts the projectile spell associated with StopPoseRight and the selected element.
    /// </summary>
    public void CastStopPoseSpell()
    {
        switch (selectedMagicElement)
        {
            case ElementType.Fire:
                TryCast(SpellType.Fireball);
                break;
            case ElementType.Water:
                TryCast(SpellType.Waterball);
                break;
            case ElementType.Air:
                TryCast(SpellType.Airball);
                break;
        }
    }

    /// <summary>
    /// Casts the target-area spell associated with RockPoseRight and the selected element.
    /// </summary>
    public void CastRockPoseSpell()
    {
        switch (selectedMagicElement)
        {
            case ElementType.Water:
                TryCast(SpellType.WaterCrystals);
                break;
            case ElementType.Earth:
                TryCast(SpellType.GroundAoe);
                break;
            case ElementType.Air:
                TryCast(SpellType.Tornado);
                break;
            default:
                Debug.Log("[PlayerSpellCaster] Fire has no RockPoseRight spell yet.");
                break;
        }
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

        Pose projectilePose = default;

        if (definition.CastMode == SpellCastMode.ProjectileFromHand &&
            (handSource == null || !handSource.TryGetSpellPose(out projectilePose)))
        {
            Debug.LogWarning(
                $"[PlayerSpellCaster] Cannot cast {spellType}: hand pose is unavailable.");
            return false;
        }

        nextAllowedCastTime = Time.time + definition.Cooldown;
        StartCoroutine(CastAfterDelay(definition, target, projectilePose));

        Debug.Log($"[PlayerSpellCaster] Accepted {spellType} cast for {target}.");

        return true;
    }

    /// <summary>
    /// Delays the actual spell spawn if the spell definition requires it.
    /// </summary>
    /// <param name="definition">The spell configuration to cast.</param>
    /// <param name="target">The selected target at cast time.</param>
    /// <param name="projectilePose">The hand pose captured when the cast was accepted.</param>
    /// <returns>Coroutine enumerator.</returns>
    private IEnumerator CastAfterDelay(
        SpellDefinition definition,
        ISpellTarget target,
        Pose projectilePose)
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
                SpawnProjectileFromHand(definition, target, projectilePose);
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
    /// <param name="handPose">The hand pose captured when the cast was accepted.</param>
    private void SpawnProjectileFromHand(
        SpellDefinition definition,
        ISpellTarget target,
        Pose handPose)
    {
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
        Debug.Log(
            $"[PlayerSpellCaster] Spawned {definition.SpellType} at " +
            $"{visualObject.transform.position} toward {aimPoint}.");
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

        SpawnSpellObject(definition, tilePoint, tileRotation, forceOneShot: true);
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

        NotifyTargetImpact(target, definition, impactPoint);
    }

    /// <summary>
    /// Notifies the selected target that a tile spell has impacted it.
    /// </summary>
    /// <param name="target">The selected spell target.</param>
    /// <param name="spellType">The spell type that caused the impact.</param>
    /// <param name="impactPoint">The world-space impact point.</param>
    private void NotifyTargetImpact(
        ISpellTarget target,
        SpellDefinition definition,
        Vector3 impactPoint)
    {
        if (target is not MonoBehaviour targetBehaviour)
            return;

        SpellImpact impact = new SpellImpact(
            definition.SpellType,
            definition.Element,
            definition.BaseDamage,
            impactPoint,
            gameObject);

        SpellImpactDispatcher.Dispatch(targetBehaviour, impact);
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
    /// <param name="forceOneShot">True to disable looping on all spawned particle systems.</param>
    /// <returns>The spawned spell object.</returns>
    private GameObject SpawnSpellObject(
        SpellDefinition definition,
        Vector3 basePosition,
        Quaternion baseRotation,
        bool forceOneShot = false)
    {
        Vector3 finalPosition =
            basePosition + baseRotation * definition.SpawnPositionOffset;

        Quaternion finalRotation =
            baseRotation * Quaternion.Euler(definition.SpawnEulerOffset);

        GameObject spellObject = Instantiate(
            definition.SpellPrefab,
            finalPosition,
            finalRotation);

        spellObject.transform.localScale = Vector3.Scale(
            spellObject.transform.localScale,
            definition.SpawnScale);

        if (definition.ParticleSpatialScaleMode == ParticleSpatialScaleMode.Hierarchy)
            spellObject.transform.localScale *= definition.ParticleSpatialScale;

        ParticleSystem[] particleSystems =
            spellObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem.MainModule main = particleSystems[i].main;

            if (definition.ParticleSpatialScaleMode == ParticleSpatialScaleMode.Hierarchy)
            {
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            else
            {
                ApplyParticlePropertyScale(
                    particleSystems[i],
                    spellObject.transform,
                    definition.ParticleSpatialScale);
            }

            main.simulationSpeed *= definition.EffectSimulationSpeed;

            if (forceOneShot)
                main.loop = false;

            if (definition.ProjectileVisualFollowsHitProxy)
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.loop = true;
                particleSystems[i].Play(withChildren: false);
            }
        }

        Animator[] effectAnimators =
            spellObject.GetComponentsInChildren<Animator>(includeInactive: true);

        for (int i = 0; i < effectAnimators.Length; i++)
            effectAnimators[i].speed *= definition.EffectSimulationSpeed;

        if (definition.EffectLifetime > 0f)
            Destroy(spellObject, definition.EffectLifetime);

        return spellObject;
    }

    private static void ApplyParticlePropertyScale(
        ParticleSystem particleSystem,
        Transform effectRoot,
        float scale)
    {
        if (particleSystem == null || Mathf.Approximately(scale, 1f))
            return;

        ParticleSystem.MainModule main = particleSystem.main;
        main.startSizeMultiplier *= scale;
        main.startSpeedMultiplier *= scale;

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.scale *= scale;

        if (particleSystem.transform != effectRoot)
            particleSystem.transform.localPosition *= scale;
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

    private void CycleSelectedMagicElement(int direction)
    {
        int count = Enum.GetValues(typeof(ElementType)).Length;

        if (count <= 0)
            return;

        int next = ((int)selectedMagicElement + direction) % count;

        if (next < 0)
            next += count;

        SetSelectedMagicElement((ElementType)next);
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
            definition.Element,
            definition.BaseDamage,
            direction,
            definition.ProjectileSpeed,
            definition.ProjectileHitRadius,
            definition.EffectLifetime,
            definition.ProjectileHitLayers,
            visualObject,
            definition.ImpactVfxPrefab,
            definition.ProjectileVisualFollowsHitProxy);
    }

}
