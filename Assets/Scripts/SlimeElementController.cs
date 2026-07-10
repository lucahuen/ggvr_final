using System;
using System.Collections;
using UnityEngine;

public class SlimeElementController : MonoBehaviour
{

    [Header("Current State")]
    [SerializeField] private ElementType currentElement = ElementType.Water;
    [SerializeField] private Light auraLight;


    [Header("Transition Settings")]
    [Tooltip("Duration of element change in seconds.")]
    [SerializeField] private float transitionDuration = 0.4f;

    private Coroutine transitionCoroutine;
    private Color activeColor;
    private float activeIntensity;
    [SerializeField] private Renderer slimeRenderer;
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private MaterialPropertyBlock propBlock;

    [Header("Aura Particle Systems (one per element)")]
    [Tooltip("Particle system used for the Fire aura.")]
    [SerializeField] private ParticleSystem fireParticles;
    [Tooltip("Particle system used for the Water aura.")]
    [SerializeField] private ParticleSystem waterParticles;
    [Tooltip("Particle system used for the Air aura.")]
    [SerializeField] private ParticleSystem airParticles;
    [Tooltip("Particle system used for the Earth aura.")]
    [SerializeField] private ParticleSystem earthParticles;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        activeColor = currentElement.GetColor();
        activeIntensity = currentElement.GetIntensity();

        if (slimeRenderer != null)
        {
            propBlock = new MaterialPropertyBlock();
            slimeRenderer.material.EnableKeyword("_EMISSION");
        }

        ApplyColorImmediately(activeColor, activeIntensity);
    }


    [SerializeField] private float randomSwitchInterval = 4f;
    private float randomSwitchTimer = 0f;

    private void Update()
    {
        randomSwitchTimer += Time.deltaTime;

        if (randomSwitchTimer >= randomSwitchInterval)
        {
            randomSwitchTimer = 0f;
            SetElement(GetRandomDifferentElement(currentElement));
        }
    }


    public ElementType GetCurrentElement()
    {
        return currentElement;
    }


    // Debug purpose
    private ElementType GetRandomDifferentElement(ElementType exclude)
    {
        Array values = Enum.GetValues(typeof(ElementType));

        if (values.Length <= 1)
        {
            return exclude;
        }

        ElementType candidate;
        do
        {
            candidate = (ElementType)values.GetValue(UnityEngine.Random.Range(0, values.Length));
        }
        while (candidate == exclude);

        return candidate;
    }



    private void SetElement(ElementType newElement)
    {
        Debug.Log($"Changing element from {currentElement} to {newElement}");
        if (currentElement == newElement) return;

        currentElement = newElement;
        Color targetColor = currentElement.GetColor();
        float targetIntensity = currentElement.GetIntensity();

        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        transitionCoroutine = StartCoroutine(TransitionToElementColor(targetColor, targetIntensity));
    }


    private IEnumerator TransitionToElementColor(Color targetColor, float targetIntensity)
    {
        Color startColor = activeColor;
        float startIntensity = activeIntensity;
        float elapsedTime = 0f;

        while (elapsedTime < transitionDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / transitionDuration;

            // interpolation of color
            activeColor = Color.Lerp(startColor, targetColor, t);
            activeIntensity = Mathf.Lerp(startIntensity, targetIntensity, t);

            ApplyColorImmediately(activeColor, activeIntensity);
            yield return null;
        }

        activeColor = targetColor;
        activeIntensity = targetIntensity;
        ApplyColorImmediately(activeColor, activeIntensity);
    }


    private void ApplyColorImmediately(Color color, float intensity)
    {
        if (auraLight != null)
        {
            auraLight.color = color;
            auraLight.intensity = intensity;
        }

        if (slimeRenderer != null)
        {
            propBlock ??= new MaterialPropertyBlock();
            slimeRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(EmissionColorId, color); 
            slimeRenderer.SetPropertyBlock(propBlock);
        }
        updateParticles();
    }

    void updateParticles()
    {
        fireParticles.gameObject.SetActive(currentElement == ElementType.Fire);
        waterParticles.gameObject.SetActive(currentElement == ElementType.Water);
        airParticles.gameObject.SetActive(currentElement == ElementType.Air);
        earthParticles.gameObject.SetActive(currentElement == ElementType.Earth);
    }


}