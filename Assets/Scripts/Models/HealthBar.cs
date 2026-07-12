using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class HealthBar : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private Enemy enemy;
    [SerializeField] private Image selectionBackground;
    [SerializeField] private Color selectedBackgroundColor = new Color(1f, 0.72f, 0.08f, 1f);
    [SerializeField] private Color selectedPulseColor = new Color(1f, 0.95f, 0.45f, 1f);
    [Min(0f)]
    [SerializeField] private float selectedPulseSpeed = 4f;

    private Transform cam;
    private Color normalBackgroundColor = Color.black;
    private Outline selectionOutline;
    private bool isSelected;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Start()
    {
        ResolveCamera();
    }

    void LateUpdate()
    {
        if (cam == null)
            ResolveCamera();

        if (cam != null)
            transform.LookAt(transform.position + cam.forward, cam.up);

        UpdateSelectionPulse();
    }

    /// <summary>
    /// Binds the bar to an enemy and refreshes its displayed health immediately.
    /// </summary>
    /// <param name="targetEnemy">Enemy whose health is displayed.</param>
    public void Bind(Enemy targetEnemy)
    {
        if (enemy == targetEnemy)
        {
            Refresh();
            return;
        }

        Unsubscribe();
        enemy = targetEnemy;
        Subscribe();
        Refresh();
    }

    /// <summary>
    /// Applies or removes the gaze-target highlight.
    /// </summary>
    /// <param name="selected">True when this enemy is the current spell target.</param>
    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (selectionBackground != null)
        {
            selectionBackground.color = selected
                ? selectedBackgroundColor
                : normalBackgroundColor;
        }

        if (selectionOutline != null)
            selectionOutline.enabled = selected;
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
        if (fill == null)
            return;

        float percent = max > 0f ? current / max : 0f;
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
        if (fill == null)
            return;

        percent = Mathf.Clamp01(percent);

        fill.localScale = new Vector3(percent, 1f, 1f);
    }

    private void ResolveReferences()
    {
        if (enemy == null)
            enemy = GetComponentInParent<Enemy>();

        if (fill == null)
        {
            Transform fillTransform = transform.Find("Canvas/Background/Fill");

            if (fillTransform != null)
                fill = fillTransform as RectTransform;
        }

        if (selectionBackground == null)
        {
            Image[] images = GetComponentsInChildren<Image>(includeInactive: true);

            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].name == "Background")
                {
                    selectionBackground = images[i];
                    break;
                }
            }
        }

        if (selectionBackground != null)
        {
            normalBackgroundColor = selectionBackground.color;

            selectionOutline = selectionBackground.GetComponent<Outline>();

            if (selectionOutline == null)
                selectionOutline = selectionBackground.gameObject.AddComponent<Outline>();

            selectionOutline.effectDistance = new Vector2(3f, -3f);
            selectionOutline.useGraphicAlpha = false;
            selectionOutline.enabled = false;
        }
    }

    private void ResolveCamera()
    {
        Camera mainCamera = Camera.main;

        if (mainCamera != null)
            cam = mainCamera.transform;
    }

    private void Subscribe()
    {
        ResolveReferences();

        if (enemy != null)
            enemy.OnHealthChanged += HandleHealthChanged;
    }

    private void Unsubscribe()
    {
        if (enemy != null)
            enemy.OnHealthChanged -= HandleHealthChanged;
    }

    private void Refresh()
    {
        if (enemy != null)
            SetHealth(enemy.CurrentHealth, enemy.MaxHealth);
    }

    private void HandleHealthChanged(float current, float max)
    {
        SetHealth(current, max);
    }

    private void UpdateSelectionPulse()
    {
        if (!isSelected || selectionOutline == null)
            return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * selectedPulseSpeed);
        selectionOutline.effectColor = Color.Lerp(
            selectedBackgroundColor,
            selectedPulseColor,
            pulse);
    }
}
