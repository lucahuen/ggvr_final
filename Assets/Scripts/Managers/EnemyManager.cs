using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/**
 * \brief Tracks all currently active enemies and coordinates their movement and attacks
 *        during the enemy turn.
*/
public class EnemyManager : MonoBehaviour, IEnemyManager
{
    [SerializeField] private GameManager gameManager;

    [Header("Enemy Movement")]
    [Tooltip("The slime's grid cell. Melee enemies walk towards it until in range; ranged enemies ignore it and instead try to keep distance from other enemies.")]
    [FormerlySerializedAs("destination")]
    [SerializeField] private Vector2Int slimePosition;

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
     * \brief Lets every active enemy decide, one at a time, whether to attack or move this
     *        turn. Melee enemies close in on the slime; ranged enemies keep spacing from
     *        other enemies. The turn finishes once every enemy's action has completed.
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
            System.Action onEnemyDone = () =>
            {
                remaining--;
                if (remaining <= 0)
                    gameManager?.EndEnemyTurn();
            };

            if (gridManager == null)
            {
                enemy.attack(onEnemyDone);
                continue;
            }

            List<Vector2Int> otherEnemyPositions = GetOtherEnemyPositions(enemy, gridManager);
            enemy.TakeTurn(slimePosition, otherEnemyPositions, gridManager, onEnemyDone);
        }
    }

    /**
     * \brief Gathers the current grid positions of every active enemy except the given one.
     *        Computed fresh for each enemy's turn so it reflects moves already made earlier
     *        in the same enemy phase.
     * \param self The enemy to exclude.
     * \param gridManager The grid manager used to look up positions.
     * \return Grid positions of all other active enemies currently found on the grid.
    */
    private List<Vector2Int> GetOtherEnemyPositions(IEnemy self, IGridManager gridManager)
    {
        List<Vector2Int> positions = new List<Vector2Int>(activeEnemies.Count);

        foreach (IEnemy other in activeEnemies)
        {
            if (other == self)
                continue;

            Vector2Int pos = gridManager.GetUnitPosition(other.EnemyID);
            if (pos.x >= 0 && pos.y >= 0)
                positions.Add(pos);
        }

        return positions;
    }
}