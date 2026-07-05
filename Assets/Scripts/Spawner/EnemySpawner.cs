using System;
using System.Collections.Generic;
using UnityEngine;

/**
 * \brief Handles enemy instantiation and initialization. Acts as the factory for all enemy
 *        GameObjects — the only class that directly calls Instantiate for enemies.
*/
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private EnemyTypeEntry[] enemyTypes;

    private Dictionary<EnemyType, Dictionary<ElementType, GameObject>> prefabLookup;
    private int nextEnemyID = 0;

    /**
     * \brief Fired when an enemy is successfully spawned, passing the created Enemy instance.
    */
    public event Action<Enemy> OnEnemySpawned;

    /**
     * \brief Builds the prefab lookup dictionary from the serialized enemy type entries.
    */
    private void Awake()
    {
        prefabLookup = new Dictionary<EnemyType, Dictionary<ElementType, GameObject>>();

        foreach (var typeEntry in enemyTypes)
        {
            var variantDict = new Dictionary<ElementType, GameObject>();
            foreach (var variant in typeEntry.variants)
                variantDict[variant.element] = variant.prefab;

            prefabLookup[typeEntry.enemyType] = variantDict;
        }
    }

    /**
     * \brief Instantiates an enemy of the given type and element at the given world position,
     *        assigning it a unique ID. Fires OnEnemySpawned if successful.
     * \param enemyType The enemy type to spawn.
     * \param element The element variant to spawn.
     * \param worldPosition The world-space position to spawn the enemy at.
     * \return The spawned Enemy instance, or null if the type/element combination was not found.
    */
    public Enemy Spawn(EnemyType enemyType, ElementType element, Vector3 worldPosition)
    {
        if (!prefabLookup.TryGetValue(enemyType, out var variants))
        {
            Debug.LogWarning($"[EnemySpawner] Unknown enemy type: {enemyType}");
            return null;
        }

        if (!variants.TryGetValue(element, out GameObject prefab))
        {
            Debug.LogWarning($"[EnemySpawner] No variant for {enemyType} + {element}");
            return null;
        }

        GameObject go = Instantiate(prefab, worldPosition, Quaternion.identity);
        Enemy enemy = go.GetComponent<Enemy>();

        if (enemy == null)
        {
            Debug.LogWarning($"[EnemySpawner] Prefab for {enemyType}/{element} has no Enemy component.");
            Destroy(go);
            return null;
        }

        enemy.Initialize(enemy.EnemyName, nextEnemyID, enemy.Element, enemy.MaxHealth,
                         enemy.BaseDamage, enemy.AttackRange, enemy.MovementSpeed, enemy.AttackType);
        nextEnemyID++;

        OnEnemySpawned?.Invoke(enemy);
        return enemy;
    }
}