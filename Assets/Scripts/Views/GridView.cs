using System;
using UnityEngine;

/**
 * \brief Builds and manages the visual representation of the grid, instantiating one TileView per cell
 *        and reacting to GridManager events to keep visuals in sync with grid logic.
*/
public class GridView : MonoBehaviour
{
    [SerializeField] private TileView tilePrefab;

    [Header("Test Mode")]
    [SerializeField] private bool testMode = false;
    [SerializeField] private int testWidth = 5;
    [SerializeField] private int testHeight = 5;
    [SerializeField] private Vector3 testOrigin = Vector3.zero;
    [SerializeField] private float testCellSize = 1f;

    /**
     * \brief Fired when a cell is selected, passing its grid position.
    */
    public event Action<Vector2Int> OnCellSelected;

    private GridManager gridManager;
    private TileView[,] tiles;

    private Vector3 origin;
    private float cellSize;

    private Vector2Int? selectedCell;

    /**
     * \brief If test mode is enabled, creates a standalone GridManager using the test parameters
     *        and initializes the view without requiring an external GameManager.
    */
    private void Start()
    {
        if (testMode)
        {
            var testManager = new GridManager(testWidth, testHeight);
            Init(testManager, testOrigin, testCellSize);
        }
    }

    /**
     * \brief Initializes the view with a grid manager, world origin, and cell size, builds the visuals,
     *        and subscribes to the manager's events so future logic changes update the view automatically.
     * \param manager The GridManager whose data this view will represent.
     * \param origin The world-space position corresponding to cell (0, 0).
     * \param cellSize The world-space size of a single cell. Defaults to 1.
    */
    public void Init(GridManager manager, Vector3 origin, float cellSize = 1f)
    {
        if (gridManager != null)
            Unsubscribe(gridManager);

        gridManager = manager;
        this.origin = origin;
        this.cellSize = cellSize;

        Subscribe(gridManager);
        BuildVisuals();
    }

    /**
     * \brief Subscribes to the relevant GridManager events.
     * \param manager The GridManager to subscribe to.
    */
    private void Subscribe(GridManager manager)
    {
        manager.OnGridChanged += HandleGridChanged;
        manager.OnGridCleared += HandleGridCleared;
        manager.OnCellBlocked += HandleCellBlocked;
    }

    /**
     * \brief Unsubscribes from a previously subscribed GridManager's events.
     * \param manager The GridManager to unsubscribe from.
    */
    private void Unsubscribe(GridManager manager)
    {
        manager.OnGridChanged -= HandleGridChanged;
        manager.OnGridCleared -= HandleGridCleared;
        manager.OnCellBlocked -= HandleCellBlocked;
    }

    /**
     * \brief Destroys any existing tile instances and instantiates a fresh TileView for every cell
     *        in the grid, positioning, scaling, and initializing each one based on its CellType.
    */
    private void BuildVisuals()
    {
        if (tiles != null)
        {
            foreach (var t in tiles)
                if (t != null) Destroy(t.gameObject);
        }

        int w = gridManager.Width;
        int h = gridManager.Height;
        tiles = new TileView[w, h];

        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            CellType cellType = gridManager.GetCellType(x, y);
            Vector2Int pos = new Vector2Int(x, y);
            Vector3 worldPos = GridToWorld(pos);

            TileView tile = Instantiate(tilePrefab, worldPos, Quaternion.identity, transform);
            tile.transform.localScale = new Vector3(cellSize, tile.transform.localScale.y, cellSize);

            tile.Init(pos);
            tile.SetBlocked(cellType == CellType.Blocked);
            tile.OnSelected += HandleTileSelected;

            tiles[x, y] = tile;
        }

        if (testMode)
            Debug.Log($"[GridView] Grid built: {w}x{h}, cellSize={cellSize}, origin={origin}");
    }

    /**
     * \brief Converts a grid coordinate into its corresponding world-space position.
     * \param pos The grid coordinate to convert.
     * \return The world-space position of that cell.
    */
    public Vector3 GridToWorld(Vector2Int pos)
    {
        return origin + new Vector3(pos.x * cellSize, 0, pos.y * cellSize);
    }

    /**
     * \brief Rebuilds the entire visual grid. Called when the GridManager's dimensions change.
    */
    private void HandleGridChanged()
    {
        if (testMode)
            Debug.Log("[GridView] Grid changed, rebuilding visuals");

        BuildVisuals();
    }

    /**
     * \brief Resets every tile's blocked visual state. Called when the GridManager's grid is cleared.
    */
    private void HandleGridCleared()
    {
        if (testMode)
            Debug.Log("[GridView] Grid cleared, resetting tile visuals");

        foreach (var tile in tiles)
            tile.SetBlocked(false);

        selectedCell = null;
    }

    /**
     * \brief Updates the blocked visual state of a single tile. Called when the GridManager blocks a cell.
     * \param pos The grid position of the cell that was blocked.
    */
    private void HandleCellBlocked(Vector2Int pos)
    {
        if (testMode)
            Debug.Log($"[GridView] Cell blocked: {pos}");

        tiles[pos.x, pos.y].SetBlocked(true);
    }

    /**
     * \brief Handles a tile's selection by deselecting the previously selected cell (if any),
     *        marking the new cell as selected, and broadcasting the OnCellSelected event.
     * \param pos The grid position of the tile that was selected.
    */
    private void HandleTileSelected(Vector2Int pos)
    {
        if (testMode)
            Debug.Log($"[GridView] Tile selected: {pos}");

        DeselectCurrent();

        SetSelected(pos, true);
        selectedCell = pos;

        OnCellSelected?.Invoke(pos);
    }

    /**
     * \brief Deselects the currently selected cell, if one exists.
    */
    private void DeselectCurrent()
    {
        if (!selectedCell.HasValue) return;

        if (testMode)
            Debug.Log($"[GridView] Tile deselected: {selectedCell.Value}");

        SetSelected(selectedCell.Value, false);
        selectedCell = null;
    }

    /**
     * \brief Sets the hover visual state of the tile at the given position.
     * \param pos The grid position of the tile.
     * \param isHovering True if the tile should display its hover state.
    */
    public void SetHover(Vector2Int pos, bool isHovering)
    {
        if (testMode)
            Debug.Log($"[GridView] Hover {(isHovering ? "enter" : "exit")}: {pos}");

        tiles[pos.x, pos.y].SetHover(isHovering);
    }

    /**
     * \brief Sets the selected visual state of the tile at the given position.
     * \param pos The grid position of the tile.
     * \param selected True if the tile should display its selected state.
    */
    public void SetSelected(Vector2Int pos, bool selected) => tiles[pos.x, pos.y].SetSelected(selected);
}