using System.Collections.Generic;
using UnityEngine;

/**
 * \brief Editor-configurable helper for placing enemy prefabs onto the grid.
 *        Define prefab/grid-position pairs in the Inspector; on Start (or on demand)
 *        each one is instantiated, inserted into the GridManager, snapped to the
 *        matching world position, and registered with the EnemyManager.
*/
public class MockEnemyPlacer : MonoBehaviour
{
    [System.Serializable]
    public struct EnemyPlacement
    {
        public Enemy enemyPrefab;
        public Vector2Int gridPosition;
    }

    [SerializeField] private GameManager gameManager;
    [SerializeField] private EnemyManager enemyManager;
    [SerializeField] private bool placeOnStart = true;
    [SerializeField] private List<EnemyPlacement> placements = new List<EnemyPlacement>();

    private void Start()
    {
        if (placeOnStart)
            PlaceEnemies();
    }

    /**
     * \brief Places every configured enemy onto the grid. Safe to call again later
     *        (e.g. for a subsequent wave) as long as grid cells and enemy IDs don't clash.
    */
    [ContextMenu("Place Enemies")]
    public void PlaceEnemies()
    {
        IGridManager gridManager = gameManager?.GridManager;
        if (gridManager == null)
        {
            Debug.LogWarning("[EnemyPlacer] No GridManager available (GameManager not assigned or grid not yet initialized).");
            return;
        }

        foreach (EnemyPlacement placement in placements)
            PlaceEnemy(placement.enemyPrefab, placement.gridPosition, gridManager);
    }

    /**
     * \brief Instantiates and places a single enemy prefab at a specific grid cell.
     *        Useful for spawning enemies at runtime (e.g. from a wave manager) outside
     *        of the pre-configured placements list.
     * \param enemyPrefab The Enemy prefab to instantiate.
     * \param gridPosition The grid cell to place it on.
     * \return The spawned Enemy instance, or null if placement failed.
    */
    public Enemy PlaceEnemyAt(Enemy enemyPrefab, Vector2Int gridPosition)
    {
        IGridManager gridManager = gameManager?.GridManager;
        if (gridManager == null)
        {
            Debug.LogWarning("[EnemyPlacer] No GridManager available (GameManager not assigned or grid not yet initialized).");
            return null;
        }

        return PlaceEnemy(enemyPrefab, gridPosition, gridManager);
    }

    private Enemy PlaceEnemy(Enemy enemyPrefab, Vector2Int gridPosition, IGridManager gridManager)
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning("[EnemyPlacer] Skipping placement with no prefab assigned.");
            return null;
        }

        if (!gridManager.isCellAvailable(gridPosition.x, gridPosition.y))
        {
            Debug.LogWarning($"[EnemyPlacer] Cell {gridPosition} is not available, skipping {enemyPrefab.name}.");
            return null;
        }

        Enemy enemy = Instantiate(enemyPrefab);
        enemy.name = $"{enemyPrefab.name} ({enemy.EnemyID})";

        gridManager.InsertUnit(gridPosition.x, gridPosition.y, enemy.EnemyID);
        enemy.transform.position = gridManager.GetWorldPositionByUnitID(enemy.EnemyID);

        enemyManager?.RegisterEnemy(enemy);
        enemy.OnDeath += HandleEnemyDeath;

        return enemy;
    }

    /**
     * \brief Cleans up an enemy's grid cell and manager registration once it dies.
     * \param enemy The enemy that died.
    */
    private void HandleEnemyDeath(Enemy enemy)
    {
        enemyManager?.UnregisterEnemy(enemy);
        gameManager?.GridManager?.RemoveUnitByID(enemy.EnemyID);
        enemy.OnDeath -= HandleEnemyDeath;
    }
}