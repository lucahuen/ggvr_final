using UnityEngine;

/// <summary>
/// Defines one visible magic book spread with left and right page content prefabs.
/// </summary>
[System.Serializable]
public sealed class MagicBookPageSpread
{
    [Tooltip("Optional editor label for this spread, for example 'Spells 1-2' or 'Fire / Ice'.")]
    [SerializeField] private string displayName;

    [Tooltip("Prefab spawned on the left page for this spread.")]
    [SerializeField] private GameObject leftPagePrefab;

    [Tooltip("Prefab spawned on the right page for this spread.")]
    [SerializeField] private GameObject rightPagePrefab;

    public string DisplayName => displayName;
    public GameObject LeftPagePrefab => leftPagePrefab;
    public GameObject RightPagePrefab => rightPagePrefab;
}