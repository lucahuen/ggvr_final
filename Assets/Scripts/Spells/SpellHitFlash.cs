using System.Collections;
using UnityEngine;

/// <summary>
/// Briefly changes target renderers to a hit color when a spell impact is received.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpellHitFlash : MonoBehaviour, ISpellImpactReceiver
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [Header("Renderers")]
    [SerializeField] private Renderer[] targetRenderers;

    [Header("Flash")]
    [SerializeField] private Color flashColor = Color.red;
    [SerializeField] private float flashDuration = 0.12f;
    [SerializeField] private float restoreDuration = 0.18f;

    private MaterialPropertyBlock propertyBlock;
    private Coroutine flashCoroutine;
    private Color[] originalColors;
    private int[] colorPropertyIds;

    /// <summary>
    /// Initializes renderer data used for hit flashing.
    /// </summary>
    private void Awake()
    {
        if (targetRenderers == null || targetRenderers.Length == 0)
            targetRenderers = GetComponentsInChildren<Renderer>();

        propertyBlock = new MaterialPropertyBlock();
        CacheOriginalColors();
    }

    /// <summary>
    /// Restores original colors when this component is disabled.
    /// </summary>
    private void OnDisable()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        RestoreOriginalColors();
    }

    /// <summary>
    /// Handles a spell impact by starting the flash animation.
    /// </summary>
    /// <param name="spellType">The spell type that caused the impact.</param>
    /// <param name="impactPoint">The world-space impact point.</param>
    public void ReceiveSpellImpact(SpellType spellType, Vector3 impactPoint)
    {
        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    /// <summary>
    /// Stores the original material colors for all configured renderers.
    /// </summary>
    private void CacheOriginalColors()
    {
        originalColors = new Color[targetRenderers.Length];
        colorPropertyIds = new int[targetRenderers.Length];

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer targetRenderer = targetRenderers[i];

            if (targetRenderer == null || targetRenderer.sharedMaterial == null)
            {
                originalColors[i] = Color.white;
                colorPropertyIds[i] = BaseColorId;
                continue;
            }

            Material material = targetRenderer.sharedMaterial;

            if (material.HasProperty(BaseColorId))
            {
                originalColors[i] = material.GetColor(BaseColorId);
                colorPropertyIds[i] = BaseColorId;
            }
            else if (material.HasProperty(ColorId))
            {
                originalColors[i] = material.GetColor(ColorId);
                colorPropertyIds[i] = ColorId;
            }
            else
            {
                originalColors[i] = Color.white;
                colorPropertyIds[i] = BaseColorId;
            }
        }
    }

    /// <summary>
    /// Runs the hit flash and restores original colors.
    /// </summary>
    /// <returns>Coroutine enumerator.</returns>
    private IEnumerator FlashRoutine()
    {
        SetRendererColors(flashColor);

        if (flashDuration > 0f)
            yield return new WaitForSeconds(flashDuration);

        float elapsed = 0f;

        while (elapsed < restoreDuration)
        {
            elapsed += Time.deltaTime;
            float t = restoreDuration > 0f ? Mathf.Clamp01(elapsed / restoreDuration) : 1f;

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                Color color = Color.Lerp(flashColor, originalColors[i], t);
                SetRendererColor(i, color);
            }

            yield return null;
        }

        RestoreOriginalColors();
        flashCoroutine = null;
    }

    /// <summary>
    /// Applies one color to all configured renderers.
    /// </summary>
    /// <param name="color">The color to apply.</param>
    private void SetRendererColors(Color color)
    {
        for (int i = 0; i < targetRenderers.Length; i++)
            SetRendererColor(i, color);
    }

    /// <summary>
    /// Applies one color to a configured renderer.
    /// </summary>
    /// <param name="index">The renderer array index.</param>
    /// <param name="color">The color to apply.</param>
    private void SetRendererColor(int index, Color color)
    {
        if (targetRenderers == null || index < 0 || index >= targetRenderers.Length)
            return;

        Renderer targetRenderer = targetRenderers[index];

        if (targetRenderer == null || propertyBlock == null)
            return;

        targetRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(colorPropertyIds[index], color);
        targetRenderer.SetPropertyBlock(propertyBlock);
    }

    /// <summary>
    /// Restores the original renderer colors.
    /// </summary>
    private void RestoreOriginalColors()
    {
        if (targetRenderers == null || originalColors == null)
            return;

        for (int i = 0; i < targetRenderers.Length; i++)
            SetRendererColor(i, originalColors[i]);
    }
}