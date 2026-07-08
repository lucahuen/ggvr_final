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
     * \brief Moves every active enemy one grid cell towards the configured destination,
     *        then starts its attack. The turn finishes once all attacks are complete.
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

        int remaining = activeEnemies.Count;

        foreach (IEnemy enemy in activeEnemies)
        {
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