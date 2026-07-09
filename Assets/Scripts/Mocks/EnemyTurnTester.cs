using UnityEngine;
using UnityEngine.InputSystem;

/**
 * \brief Test-only helper for manually triggering enemy turns and inspecting enemy
 *        positions, without waiting on GameManager's player-turn timer.
 *        Space: trigger one enemy turn. P: log every active enemy's grid position.
*/
public class EnemyTurnTester : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private EnemyManager enemyManager;

    private void Update()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Debug.Log("[EnemyTurnTester] Manually triggering enemy turn.");
            enemyManager?.playTurn();
        }

        if (Keyboard.current.pKey.wasPressedThisFrame)
            LogAllEnemyPositions();
    }

    /**
     * \brief Logs every active Enemy's name, attack type, and current grid position.
    */
    private void LogAllEnemyPositions()
    {
        IGridManager gridManager = gameManager?.GridManager;
        if (gridManager == null)
        {
            Debug.LogWarning("[EnemyTurnTester] No GridManager available.");
            return;
        }

        foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsInactive.Exclude))
        {
            Vector2Int pos = gridManager.GetUnitPosition(enemy.EnemyID);
            Debug.Log($"[EnemyTurnTester] {enemy.name} ({enemy.AttackType}) at {pos}");
        }
    }
}