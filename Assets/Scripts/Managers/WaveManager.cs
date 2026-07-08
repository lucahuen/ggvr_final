using System;
using System.Collections;
using UnityEngine;

/**
 * \brief Manages the wave lifecycle for a level: runs through a sequence of WaveData assets,
 *        spawning enemies entry by entry via EnemySpawner, and advances to the next wave once
 *        all enemies from the current wave are dead.
*/
public class WaveManager : MonoBehaviour
{
    private enum WaveState
    {
        Idle,
        Spawning,
        WaitingForClear,
        BetweenWaves,
        LevelComplete
    }

    private WaveState state = WaveState.Idle;

    [SerializeField] private WaveData[] waves;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private EnemyManager enemyManager;

    /**
     * \brief Fired when a new wave starts, passing the wave index (0-based).
    */
    public event Action<int> OnWaveStarted;

    /**
     * \brief Fired when a wave is cleared (all enemies dead).
    */
    public event Action<int> OnWaveCleared;

    /**
     * \brief Fired when all waves in the level are complete.
    */
    public event Action OnLevelComplete;

    private int currentWaveIndex = 0;
    private int livingEnemies = 0;

    private GridManager gridManager;

    /**
     * \brief Inititializes the WaveManager
     * \param name="gridManager" the gridManager of the scene       
    */
    public void Init(GridManager gridManager)
    {
        this.gridManager = gridManager;
    }

    /**
     * \brief Starts the wave sequence from the beginning. Call this from GameManager
     *        when the level begins.
    */
    public void StartLevel()
    {
        if (state != WaveState.Idle)
        {
            Debug.LogWarning("[WaveManager] StartLevel called but not in Idle state.");
            return;
        }

        currentWaveIndex = 0;
        StartCoroutine(RunWave(currentWaveIndex));
    }

    /**
     * \brief Called when a spawned enemy dies. Decrements the living enemy count and
     *        advances the wave state if all enemies are gone.
    */
    public void NotifyEnemyDied()
    {
        if (state != WaveState.WaitingForClear) return;

        livingEnemies--;
        Debug.Log($"[WaveManager] Enemy died. Remaining: {livingEnemies}");

        if (livingEnemies <= 0)
            OnCurrentWaveCleared();
    }

    /**
     * \brief Runs a single wave: iterates through its entries, waits the specified
     *        delay before each group, spawns them, then waits for all enemies to die.
    */
    private IEnumerator RunWave(int waveIndex)
    {
        state = WaveState.Spawning;
        livingEnemies = 0;

        WaveData wave = waves[waveIndex];
        Debug.Log($"[WaveManager] Starting wave {waveIndex + 1}/{waves.Length}");
        OnWaveStarted?.Invoke(waveIndex);

        foreach (WaveEntry entry in wave.entries)
        {
            yield return new WaitForSeconds(entry.delayBefore);

            for (int i = 0; i < entry.count; i++)
            {
                SpawnEnemy(entry.enemyType, entry.element);
            }
        }

        state = WaveState.WaitingForClear;
        Debug.Log($"[WaveManager] Wave {waveIndex + 1} fully spawned. Waiting for {livingEnemies} enemies to die.");
    }

    /**
     * \brief Called internally when all enemies in the current wave are dead.
    */
    private void OnCurrentWaveCleared()
    {
        Debug.Log($"[WaveManager] Wave {currentWaveIndex + 1} cleared.");
        OnWaveCleared?.Invoke(currentWaveIndex);

        currentWaveIndex++;

        if (currentWaveIndex >= waves.Length)
        {
            state = WaveState.LevelComplete;
            Debug.Log("[WaveManager] All waves complete. Level done.");
            OnLevelComplete?.Invoke();
        }
        else
        {
            state = WaveState.BetweenWaves;
            float delay = waves[currentWaveIndex - 1].timeBetweenWaves;
            StartCoroutine(StartNextWaveAfterDelay(delay));
        }
    }

    /**
     * \brief Waits for the between-wave cooldown, then starts the next wave.
    */
    private IEnumerator StartNextWaveAfterDelay(float delay)
    {
        Debug.Log($"[WaveManager] Next wave in {delay} seconds...");
        yield return new WaitForSeconds(delay);
        StartCoroutine(RunWave(currentWaveIndex));
    }

    /**
     * \brief Requests a spawn from EnemySpawner, subscribes to the enemy's OnDeath event,
     *        and registers the enemy with EnemyManager.
     * \param enemyType The enemy type to spawn.
     * \param element The element variant to spawn.
    */
    private void SpawnEnemy(EnemyType enemyType, ElementType element)
    {
        Vector2Int? spawnCell = gridManager.GetRandomOpenSpawnPoint();

        if (spawnCell == null)
        {
            Debug.LogWarning("[WaveManager] No open spawn points available, skipping spawn.");
            livingEnemies--;
            return;
        }

        Vector3 spawnPos = gridManager.GetWorldPositionByCell(spawnCell.Value.x, spawnCell.Value.y);

        Enemy enemy = enemySpawner.Spawn(enemyType, element, spawnPos);

        if (enemy == null) return;

        gridManager.InsertUnit(spawnCell.Value.x, spawnCell.Value.y, enemy.EnemyID);
        enemy.OnDeath += HandleEnemyDied;
        enemyManager.RegisterEnemy(enemy);
        livingEnemies++;
    }

    /**
     * \brief Handles an enemy's death event: unsubscribes, unregisters from EnemyManager,
     *        and notifies the wave counter.
     * \param enemy The enemy that died.
    */
    private void HandleEnemyDied(Enemy enemy)
    {
        enemy.OnDeath -= HandleEnemyDied;
        gridManager.RemoveUnitByID(enemy.EnemyID);
        enemyManager.UnregisterEnemy(enemy);
        NotifyEnemyDied();
    }
}