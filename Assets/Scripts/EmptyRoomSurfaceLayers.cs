using System;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class EmptyRoomSurfaceLayers : MonoBehaviour
{
    [SerializeField] private int floorLayer = 3;
    [SerializeField] private int wallLayer = 9;

    private void Awake() => ApplyLayers();
    private void OnValidate() => ApplyLayers();

    [ContextMenu("Apply Surface Layers")]
    public void ApplyLayers()
    {
        Transform[] descendants = GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < descendants.Length; i++)
        {
            int layer = ResolveSurfaceLayer(descendants[i]);
            if (layer >= 0)
                descendants[i].gameObject.layer = layer;
        }
    }

    private int ResolveSurfaceLayer(Transform current)
    {
        for (Transform ancestor = current; ancestor != null; ancestor = ancestor.parent)
        {
            if (ancestor == transform)
                break;

            if (ancestor.name.IndexOf("Wall", StringComparison.OrdinalIgnoreCase) >= 0)
                return wallLayer;

            if (ancestor.name.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0)
                return floorLayer;
        }

        return -1;
    }
}
