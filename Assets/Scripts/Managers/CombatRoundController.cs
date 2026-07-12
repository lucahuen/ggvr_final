using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/**
 * \brief Tracks scene enemies and completes a combat round when all of them are dead.
 *
 * The controller does not own spawning. This keeps it reusable for fixed prototype
 * encounters as well as enemies created by a separate wave or spawn system.
 */
[DisallowMultipleComponent]
public sealed class CombatRoundController : MonoBehaviour
{
    [SerializeField] private UnityEvent onRoundCompleted;

    private readonly List<Enemy> livingEnemies = new List<Enemy>();
    private bool completed;

    public int LivingEnemyCount => livingEnemies.Count;
    public bool IsCompleted => completed;

    /** \brief Fired once after the last tracked enemy dies. */
    public event Action RoundCompleted;

    private void Start()
    {
        Enemy[] sceneEnemies = FindObjectsByType<Enemy>(FindObjectsInactive.Exclude);

        for (int i = 0; i < sceneEnemies.Length; i++)
        {
            Enemy enemy = sceneEnemies[i];

            if (enemy == null || enemy.IsDead() || livingEnemies.Contains(enemy))
                continue;

            livingEnemies.Add(enemy);
            enemy.OnDeath += HandleEnemyDeath;
        }

        if (livingEnemies.Count == 0)
            Debug.LogWarning("[CombatRound] No living enemies were found in the scene.");
        else
            Debug.Log($"[CombatRound] Round started with {livingEnemies.Count} enemy/enemies.");
    }

    private void OnDestroy()
    {
        for (int i = 0; i < livingEnemies.Count; i++)
        {
            if (livingEnemies[i] != null)
                livingEnemies[i].OnDeath -= HandleEnemyDeath;
        }
    }

    private void HandleEnemyDeath(Enemy enemy)
    {
        if (enemy != null)
            enemy.OnDeath -= HandleEnemyDeath;

        livingEnemies.Remove(enemy);

        if (!completed && livingEnemies.Count == 0)
        {
            completed = true;
            Debug.Log("[CombatRound] Round completed.");
            RoundCompleted?.Invoke();
            onRoundCompleted?.Invoke();
        }
    }
}
