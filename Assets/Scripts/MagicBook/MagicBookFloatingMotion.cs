using UnityEngine;

/// <summary>
/// Adds subtle floating motion to the visible magic book without affecting its follow anchor.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookFloatingMotion : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Magic book controller used to blend floating motion in and out based on open progress.")]
    [SerializeField] private MagicBookController bookController;

    [Header("Position Motion")]
    [Tooltip("Local position amplitude for the floating motion.")]
    [SerializeField] private Vector3 positionAmplitude = new Vector3(0f, 0.015f, 0f);

    [Tooltip("Position floating frequency in cycles per second.")]
    [SerializeField] private float positionFrequency = 0.8f;

    [Header("Rotation Motion")]
    [Tooltip("Local rotation amplitude in degrees for subtle floating tilt.")]
    [SerializeField] private Vector3 rotationAmplitude = new Vector3(1.5f, 2.0f, 1.0f);

    [Tooltip("Rotation floating frequency in cycles per second.")]
    [SerializeField] private float rotationFrequency = 0.6f;

    [Header("Blending")]
    [Tooltip("If enabled, floating motion fades in based on the book open progress.")]
    [SerializeField] private bool useBookVisibility = true;

    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;

    /// <summary>
    /// Stores the initial local transform used as the floating base pose.
    /// </summary>
    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
    }

    /// <summary>
    /// Updates the floating offset every frame.
    /// </summary>
    private void Update()
    {
        float visibilityWeight = GetVisibilityWeight();

        if (visibilityWeight <= 0f)
        {
            transform.localPosition = initialLocalPosition;
            transform.localRotation = initialLocalRotation;
            return;
        }

        float time = Time.time;

        Vector3 positionOffset = new Vector3(
            Mathf.Sin(time * positionFrequency * Mathf.PI * 2f) * positionAmplitude.x,
            Mathf.Sin(time * positionFrequency * Mathf.PI * 2f) * positionAmplitude.y,
            Mathf.Sin(time * positionFrequency * Mathf.PI * 2f) * positionAmplitude.z);

        Vector3 rotationOffset = new Vector3(
            Mathf.Sin(time * rotationFrequency * Mathf.PI * 2f) * rotationAmplitude.x,
            Mathf.Sin((time + 0.37f) * rotationFrequency * Mathf.PI * 2f) * rotationAmplitude.y,
            Mathf.Sin((time + 0.71f) * rotationFrequency * Mathf.PI * 2f) * rotationAmplitude.z);

        transform.localPosition =
            initialLocalPosition + positionOffset * visibilityWeight;

        transform.localRotation =
            initialLocalRotation * Quaternion.Euler(rotationOffset * visibilityWeight);
    }

    /// <summary>
    /// Calculates how strongly the floating motion should be applied.
    /// </summary>
    /// <returns>A weight from 0 to 1.</returns>
    private float GetVisibilityWeight()
    {
        if (!useBookVisibility || bookController == null)
            return 1f;

        return Mathf.SmoothStep(0f, 1f, bookController.Progress);
    }
}