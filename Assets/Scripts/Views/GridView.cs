using System;
using UnityEngine;

/**
 * \brief Builds and manages the visual representation of the grid.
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

    public event Action<Vector2Int> OnCellSelected;

    private GridManager gridManager;
    private TileView[,] tiles;
    private Vector2Int? selectedCell;

    private void Start()
    {
        if (testMode)
        {
            var testManager = new GridManager(testWidth, testHeight, testOrigin, testCellSize);
            Init(testManager);
        }
    }

    /**
     * \brief Initializes the view with a grid manager and subscribes to its events.
     * \param manager The GridManager whose data this view will represent.
    */
    public void Init(GridManager manager)
    {
        if (gridManager != null)
            Unsubscribe(gridManager);

        gridManager = manager;
        Subscribe(gridManager);
        BuildVisuals();
    }

    private void Subscribe(GridManager manager)
    {
        manager.OnGridChanged += HandleGridChanged;
        manager.OnGridCleared += HandleGridCleared;
        manager.OnCellBlocked += HandleCellBlocked;
        manager.OnCellUnblocked += HandleCellUnblocked;
        manager.OnSpawnPointSet += HandleSpawnPointSet;
    }

    private void Unsubscribe(GridManager manager)
    {
        manager.OnGridChanged -= HandleGridChanged;
        manager.OnGridCleared -= HandleGridCleared;
        manager.OnCellBlocked -= HandleCellBlocked;
        manager.OnCellUnblocked -= HandleCellUnblocked;
        manager.OnSpawnPointSet -= HandleSpawnPointSet;
    }
    private void BuildVisuals()
    {
        if (tiles != null)
            foreach (var t in tiles)
                if (t != null) Destroy(t.gameObject);

        int w = gridManager.Width;
        int h = gridManager.Height;
        float cellSize = gridManager.CellSize;
        tiles = new TileView[w, h];

        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            CellType cellType = gridManager.GetCellType(x, y);
            Vector3 worldPos = gridManager.GetWorldPositionByCell(x, y);

            TileView tile = Instantiate(tilePrefab, worldPos, Quaternion.identity, transform);
            tile.transform.localScale = new Vector3(cellSize, tile.transform.localScale.y, cellSize);

            tile.Init(new Vector2Int(x, y));
            tile.SetBlocked(cellType == CellType.Blocked);
            tile.SetSpawnPoint(cellType == CellType.SpawnPoint);
            tile.OnSelected += HandleTileSelected;

            tiles[x, y] = tile;
        }

        if (testMode)
            Debug.Log($"[GridView] Grid built: {w}x{h}, cellSize={cellSize}, origin={gridManager.Origin}");
    }

    private void HandleGridChanged()
    {
        if (testMode) Debug.Log("[GridView] Grid changed, rebuilding visuals");
        BuildVisuals();
    }

    private void HandleGridCleared()
    {
        if (testMode) Debug.Log("[GridView] Grid cleared, resetting tile visuals");
        foreach (var tile in tiles)
        {
            tile.SetBlocked(false);
            tile.SetSpawnPoint(false);
        }
        selectedCell = null;
    }

    private void HandleCellBlocked(Vector2Int pos)
    {
        if (testMode) Debug.Log($"[GridView] Cell blocked: {pos}");
        tiles[pos.x, pos.y].SetBlocked(true);
    }

    private void HandleCellUnblocked(Vector2Int pos)
    {
        if (testMode) Debug.Log($"[GridView] Cell unblocked: {pos}");
        tiles[pos.x, pos.y].SetBlocked(false);
    }

    private void HandleTileSelected(Vector2Int pos)
    {
        if (testMode) Debug.Log($"[GridView] Tile selected: {pos}");
        DeselectCurrent();
        SetSelected(pos, true);
        selectedCell = pos;
        OnCellSelected?.Invoke(pos);
    }

    private void DeselectCurrent()
    {
        if (!selectedCell.HasValue) return;
        if (testMode) Debug.Log($"[GridView] Tile deselected: {selectedCell.Value}");
        SetSelected(selectedCell.Value, false);
        selectedCell = null;
    }

    private void HandleSpawnPointSet(Vector2Int pos)
    {
        if (testMode) Debug.Log($"[GridView] Spawn point set: {pos}");
        tiles[pos.x, pos.y].SetSpawnPoint(true);
    }

    public void SetHover(Vector2Int pos, bool isHovering) => tiles[pos.x, pos.y].SetHover(isHovering);
    public void SetSelected(Vector2Int pos, bool selected) => tiles[pos.x, pos.y].SetSelected(selected);
}