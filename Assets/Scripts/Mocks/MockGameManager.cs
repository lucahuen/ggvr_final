using UnityEngine;
using UnityEngine.InputSystem;

/**
 * \brief Owns the GridManager, initializes the GridView, and reacts to cell selection events.
 *        Not the actual GameManager but a preview of how to use the GridManager.
*/
public class MockGameManager : MonoBehaviour
{
    [SerializeField] private GridView gridView;
    [SerializeField] private WaveManager waveManager;

    [Header("Grid Settings")]
    [SerializeField] private int width = 10;
    [SerializeField] private int height = 10;
    [SerializeField] private Vector3 origin = Vector3.zero;
    [SerializeField] private float cellSize = 1f;

    [Header("Spawn Points")]
    [SerializeField] private Vector2Int[] spawnPoints;

    private GridManager gridManager;

    /**
     * \brief Instantiates the GridManager early during the Awake phase to ensure data 
     *        is available before View components run their Start logic.
    */
    private void Awake()
    {
        gridManager = new GridManager(width, height, origin, cellSize);
    }

    /**
     * \brief Initializes the GridView with the created GridManager, applies spawn points,
     *        and subscribes to selection events.
    */
    private void Start()
    {
        if (gridView != null)
        {
            gridView.Init(gridManager);
            gridView.OnCellSelected += HandleCellSelected;
        }

        ApplySpawnPoints();

        if (waveManager != null)
            waveManager.Init(gridManager);
    }

    /**
     * \brief Listens for L keypress to start the wave sequence.
    */
    private void Update()
    {
        if (Keyboard.current.lKey.wasPressedThisFrame)
        {
            if (waveManager != null)
                waveManager.StartLevel();
            else
                Debug.LogWarning("[MockGameManager] No WaveManager assigned.");
        }
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            waveManager.NextTurn();
        }
    }

    /**
     * \brief Marks all Inspector-defined spawn point positions on the grid.
    */
    private void ApplySpawnPoints()
    {
        if (spawnPoints == null) return;

        foreach (Vector2Int pos in spawnPoints)
            gridManager.SetSpawnPoint(pos.x, pos.y);
    }

    /**
     * \brief Called whenever a cell is selected in the GridView.
     * \param pos The grid position that was selected.
    */
    private void HandleCellSelected(Vector2Int pos)
    {
        Vector3 worldPos = gridManager.GetWorldPositionByCell(pos.x, pos.y);
        Debug.Log($"[GameManager] Cell selected: {pos}, world position: {worldPos}");

        gridManager.BlockCell(pos.x, pos.y);
    }

    /**
     * \brief Unsubscribes from GridView events to avoid dangling references.
    */
    private void OnDestroy()
    {
        if (gridView != null)
            gridView.OnCellSelected -= HandleCellSelected;
    }
}