using System;
using UnityEngine;

/**
 * \brief Represents a single visual tile in the grid, handling its rendering state and raycast-based selection.
*/
public class TileView : MonoBehaviour
{
    public Vector2Int GridPosition { get; private set; }
    public event Action<Vector2Int> OnSelected;

    [SerializeField] private Renderer tileRenderer;
    [SerializeField] private Collider tileCollider;

    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material hoverMaterial;
    [SerializeField] private Material selectedMaterial;
    [SerializeField] private Material spawnPointMaterial;

    private bool isSelected;
    private bool isSpawnPoint;

    /**
     * \brief Initializes the tile with its grid coordinate and resets its visual state.
     * \param gridPosition The (x, y) coordinate this tile represents on the grid.
    */
    public void Init(Vector2Int gridPosition)
    {
        GridPosition = gridPosition;
        SetSelected(false);
    }

    /**
     * \brief Sets whether the tile is blocked, disabling its visibility and raycast collider.
     * \param blocked True if the tile should be hidden and non-interactable.
    */
    public void SetBlocked(bool blocked)
    {
        tileRenderer.enabled = !blocked;
        tileCollider.enabled = !blocked;
    }

    /**
     * \brief Marks this tile visually as a spawn point.
     * \param spawnPoint True if the tile should display its spawn point state.
    */
    public void SetSpawnPoint(bool spawnPoint)
    {
        isSpawnPoint = spawnPoint;
        if (!isSelected)
            tileRenderer.material = isSpawnPoint ? spawnPointMaterial : defaultMaterial;
    }

    /**
     * \brief Updates the tile's material to reflect hover state.
     * \param isHovering True if a ray is currently hovering over the tile.
    */
    public void SetHover(bool isHovering)
    {
        if (isSelected) return;
        tileRenderer.material = isHovering ? hoverMaterial : (isSpawnPoint ? spawnPointMaterial : defaultMaterial);
    }

    /**
     * \brief Sets the selected state of the tile and updates its material.
     * \param selected True if the tile should be marked as selected.
    */
    public void SetSelected(bool selected)
    {
        isSelected = selected;
        tileRenderer.material = selected ? selectedMaterial : (isSpawnPoint ? spawnPointMaterial : defaultMaterial);
    }

    /**
     * \brief Invokes the OnSelected event, notifying listeners that this tile was selected.
    */
    public void NotifySelected()
    {
        Debug.Log($"[TileView] NotifySelected called on {GridPosition}");
        OnSelected?.Invoke(GridPosition);
    }
}