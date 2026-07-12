using UnityEngine;
using UnityEngine.InputSystem;

/**
 * \brief Test-only helper for manually triggering enemy turns and inspecting enemy
 *        positions, without waiting on GameManager's player-turn timer.
 *        T: trigger one enemy turn.
 *        P: log every active enemy's grid position.
 *        Space is intentionally NOT used to avoid conflict with PlayerManager.
*/
public class EnemyTurnTester : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private EnemyManager enemyManager;

    private void Update()
    {
        // Changed from Space to T — Space is already consumed by PlayerManager to end the player turn.
        // Using Space here caused enemies to get two turns (one from tester, one from GameLoop).
        if (Keyboard.current.tKey.wasPressedThisFrame)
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