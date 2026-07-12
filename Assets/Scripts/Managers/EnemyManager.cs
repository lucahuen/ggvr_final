using System.Collections.Generic;
using UnityEngine;

/**
 * \brief Tracks all currently active enemies and coordinates their movement and attacks
 *        during the enemy turn.
*/
public class EnemyManager : MonoBehaviour, IEnemyManager
{
    [SerializeField] private GameManager gameManager;

    [Header("Enemy Movement")]
    [Tooltip("Grid cell every enemy will try to move one step towards during its turn.")]
    [SerializeField] private Vector2Int destination;

    private List<IEnemy> activeEnemies = new List<IEnemy>();

    /**
     * \brief The destination cell enemies walk toward. Exposed so other scripts can change it at runtime.
    */
    public Vector2Int Destination
    {
        get => destination;
        set => destination = value;
    }

    /**
     * \brief Registers a newly spawned enemy as active. Called by WaveManager after spawning.
     * \param enemy The enemy to register.
    */
    public void RegisterEnemy(IEnemy enemy)
    {
        if (!activeEnemies.Contains(enemy))
            activeEnemies.Add(enemy);
    }

    /**
     * \brief Unregisters a dead enemy. Called when an enemy's OnDeath event fires.
     * \param enemy The enemy to unregister.
    */
    public void UnregisterEnemy(IEnemy enemy)
    {
        activeEnemies.Remove(enemy);
    }

    /**
     * \brief Retrieves an active enemy by its ID.
     * \param id The enemyID to look up.
     * \return The matching IEnemy instance, or null if not found.
    */
    public IEnemy GetEnemyByID(int id)
    {
        return activeEnemies.Find(e => e.EnemyID == id);
    }

    /**
     * \brief Runs the enemy turn. Gathers all enemy positions so ranged units can space out,
     *        then calls TakeTurn on each concrete Enemy instance. Falls back to the old
     *        MoveTowards + attack pattern for other IEnemy implementations.
    */
    public void playTurn()
    {
        Debug.Log("[EnemyManager] playTurn called");

        if (activeEnemies == null || activeEnemies.Count == 0)
        {
            gameManager?.EndEnemyTurn();
            return;
        }

        IGridManager gridManager = gameManager?.GridManager;

        // Collect positions of all enemies so ranged units can evaluate spacing
        List<Vector2Int> allEnemyPositions = new List<Vector2Int>();
        if (gridManager != null)
        {
            foreach (IEnemy e in activeEnemies)
            {
                Vector2Int pos = gridManager.GetUnitPosition(e.EnemyID);
                if (pos.x >= 0)
                    allEnemyPositions.Add(pos);
            }
        }

        int remaining = activeEnemies.Count;

        foreach (IEnemy enemy in activeEnemies)
        {
            if (enemy is Enemy concreteEnemy)
            {
                // Build list of OTHER enemy positions (exclude this enemy so it doesn't think it's clumped with itself)
                List<Vector2Int> otherPositions = new List<Vector2Int>();
                Vector2Int myPos = gridManager.GetUnitPosition(enemy.EnemyID);
                foreach (Vector2Int pos in allEnemyPositions)
                {
                    if (pos != myPos)
                        otherPositions.Add(pos);
                }

                concreteEnemy.TakeTurn(destination, otherPositions, gridManager, () =>
                {
                    remaining--;
                    if (remaining <= 0)
                        gameManager?.EndEnemyTurn();
                });
            }
            else
            {
                // Fallback for other IEnemy implementations
                if (gridManager != null)
                    enemy.MoveTowards(destination, gridManager);

                enemy.attack(() =>
                {
                    remaining--;
                    if (remaining <= 0)
                        gameManager?.EndEnemyTurn();
                });
            }
        }
    }
}