using System;
using UnityEngine;

/**
 * \brief Represents a single visual tile in the grid, handling its rendering state and raycast-based selection.
*/
public class TileView : MonoBehaviour
{
    /**
     * \brief The grid coordinate this tile represents.
    */
    public Vector2Int GridPosition { get; private set; }

    /**
     * \brief Fired when this tile is selected, passing its grid position.
    */
    public event Action<Vector2Int> OnSelected;

    [SerializeField] private Renderer tileRenderer;
    [SerializeField] private Collider tileCollider;

    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material hoverMaterial;
    [SerializeField] private Material selectedMaterial;

    private bool isSelected;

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
     * \brief Sets whether the tile is blocked, disabling its visibility and raycast collider accordingly.
     * \param blocked True if the tile should be hidden and non-interactable.
    */
    public void SetBlocked(bool blocked)
    {
        tileRenderer.enabled = !blocked;
        tileCollider.enabled = !blocked;
    }

    /**
     * \brief Updates the tile's material to reflect hover state, unless the tile is currently selected.
     * \param isHovering True if a ray is currently hovering over the tile.
    */
    public void SetHover(bool isHovering)
    {
        if (isSelected) return;
        tileRenderer.material = isHovering ? hoverMaterial : defaultMaterial;
    }

    /**
     * \brief Sets the selected state of the tile and updates its material accordingly.
     * \param selected True if the tile should be marked as selected.
    */
    public void SetSelected(bool selected)
    {
        isSelected = selected;
        tileRenderer.material = selected ? selectedMaterial : defaultMaterial;
    }

    /**
     * \brief Invokes the OnSelected event, notifying listeners that this tile was selected.
     * Intended to be called from the WhenSelect event on the Interactable Unity Event Wrapper.
    */
    public void NotifySelected()
    {
        OnSelected?.Invoke(GridPosition);
    }
}