using UnityEngine;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private Enemy enemy;
    private Transform cam;

    private void Start()
    {
        cam = Camera.main.transform;
    }
    void LateUpdate()
    {
        SetHealth(enemy.CurrentHealth, enemy.MaxHealth);
        transform.LookAt(transform.position + cam.forward, cam.up);
    }

    /// <summary>
    /// Updates the health bar based on the current and maximum health values.
    /// The fill amount is calculated as <c>current / max</c> and automatically
    /// clamped to the range [0, 1].
    /// </summary>
    /// <param name="current">The entity's current health.</param>
    /// <param name="max">The entity's maximum health.</param>
    public void SetHealth(float current, float max)
    {
        float percent = current / max;
        percent = Mathf.Clamp01(percent);

        fill.localScale = new Vector3(percent, 1f, 1f);
    }

    /// <summary>
    /// Updates the health bar using a normalized percentage.
    /// Pass a value between <c>0</c> (empty) and <c>1</c> (full).
    /// Values outside this range are automatically clamped.
    /// </summary>
    /// <param name="percent">
    /// The normalized fill percentage, where 0 represents an empty bar
    /// and 1 represents a completely filled bar.
    /// </param>
    public void SetPercent(float percent)
    {
        percent = Mathf.Clamp01(percent);

        fill.localScale = new Vector3(percent, 1f, 1f);
    }
}