using System;
using System.Collections.Generic;
using UnityEngine;

/**
 * \brief Manages the wave lifecycle for a level in a turn-based context.
 *        Advances state via NextTurn() called by GameManager each turn.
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
    private int pauseTurnsRemaining = 0;
    private int currentWaveTurn = 0;

    private List<WaveEntry> remainingEntries;

    private GridManager gridManager;

    /**
     * \brief Initializes the WaveManager with the scene's GridManager.
     * \param gridManager The GridManager of the scene.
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
        StartWave(currentWaveIndex);
    }

    /**
     * \brief Called by GameManager each turn to advance the wave system one step.
     *        Handles spawning, between-wave countdown, and no-op states.
    */
    public void NextTurn()
    {
        switch (state)
        {
            case WaveState.Spawning:
                HandleSpawningTurn();
                break;

            case WaveState.BetweenWaves:
                HandleBetweenWavesTurn();
                break;

            case WaveState.WaitingForClear:
            case WaveState.LevelComplete:
            case WaveState.Idle:
                break;
        }
    }

    /**
     * \brief Called when a spawned enemy dies. Decrements the living enemy count and
     *        advances the wave state if all enemies are gone. Also handles the case
     *        where all enemies die during the Spawning phase while no entries remain.
    */
    public void NotifyEnemyDied()
    {
        livingEnemies--;
        Debug.Log($"[WaveManager] Enemy died. Remaining: {livingEnemies}");

        if (livingEnemies <= 0 &&
           (state == WaveState.WaitingForClear ||
           (state == WaveState.Spawning && remainingEntries.Count == 0)))
        {
            OnCurrentWaveCleared();
        }
    }

    // -------------------------------------------------------------------------
    // Internal wave lifecycle
    // -------------------------------------------------------------------------

    /**
     * \brief Builds the entry list for the given wave and sets state to Spawning and starts the first spawning.
     * \param waveIndex The index of the wave to start.
    */
    private void StartWave(int waveIndex)
    {
        state = WaveState.Spawning;
        livingEnemies = 0;
        currentWaveTurn = 0;
        remainingEntries = new List<WaveEntry>(waves[waveIndex].entries);

        WaveData wave = waves[waveIndex];
        Debug.Log($"[WaveManager] Starting wave {waveIndex + 1}/{waves.Length}");
        OnWaveStarted?.Invoke(waveIndex);
        NextTurn();
    }

    /**
     * \brief Handles one spawning turn. Spawns all entries whose delayBefore matches
     *        the current wave turn (absolute from wave start), then increments the turn counter.
     *        Transitions to WaitingForClear when no entries remain and enemies are alive,
     *        or clears the wave immediately if none remain.
    */
    private void HandleSpawningTurn()
    {
        // spawn all entries scheduled for this turn
        for (int i = remainingEntries.Count - 1; i >= 0; i--)
        {
            if (remainingEntries[i].delayBefore == currentWaveTurn)
            {
                WaveEntry entry = remainingEntries[i];
                remainingEntries.RemoveAt(i);

                for (int j = 0; j < entry.count; j++)
                    SpawnEnemy(entry.enemyType, entry.element);
            }
        }

        currentWaveTurn++;

        if (remainingEntries.Count == 0)
        {
            if (livingEnemies <= 0)
                OnCurrentWaveCleared();
            else
                state = WaveState.WaitingForClear;
        }
    }

    /**
     * \brief Counts down the between-wave pause turns. Starts the next wave
     *        when the counter reaches zero.
    */
    private void HandleBetweenWavesTurn()
    {
        pauseTurnsRemaining--;
        Debug.Log($"[WaveManager] Next wave in {pauseTurnsRemaining} turns...");

        if (pauseTurnsRemaining <= 0)
            StartWave(currentWaveIndex);
    }

    /**
     * \brief Called internally when all enemies in the current wave are dead.
     *        Either starts the between-wave countdown or ends the level.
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
            pauseTurnsRemaining = waves[currentWaveIndex - 1].turnsBetweenWaves;
            Debug.Log($"[WaveManager] Between waves. Next wave in {pauseTurnsRemaining} turns.");
        }
    }

    /**
     * \brief Requests a spawn from EnemySpawner, places the enemy on a random open
     *        spawn point, and registers it with GridManager and EnemyManager.
     * \param enemyType The enemy type to spawn.
     * \param element The element variant to spawn.
    */
    private void SpawnEnemy(EnemyType enemyType, ElementType element)
    {
        Vector2Int? spawnCell = gridManager.GetRandomOpenSpawnPoint();

        if (spawnCell == null)
        {
            Debug.LogWarning("[WaveManager] No open spawn points available, skipping spawn.");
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
     * \brief Handles an enemy's death event. Unsubscribes from OnDeath, removes the
     *        enemy from GridManager and EnemyManager, and notifies the wave counter.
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