using UnityEngine;
using System;

/**
 * \brief Coordinates enemy attacks for the current enemy turn.
 */
public class EnemyManager : MonoBehaviour, IEnemyManager
{
	[SerializeField] private MonoBehaviour[] enemies;
	[SerializeField] private GameManager gameManager;

	/**
	 * \brief Start every configured enemy attack and finish the turn once all are complete.
	 */
	public void playTurn()
	{
		Debug.Log("[EnemyManager] playTurn called");

		if (enemies == null || enemies.Length == 0)
		{
			gameManager?.EndEnemyTurn();
			return;
		}

		int remainingEnemies = 0;
		foreach (MonoBehaviour enemyComponent in enemies)
		{
			if (enemyComponent is IEnemy enemy)
			{
				remainingEnemies++;
				enemy.attack(() =>
				{
					remainingEnemies--;
					if (remainingEnemies <= 0)
					{
						gameManager?.EndEnemyTurn();
					}
				});
			}
			else if (enemyComponent != null)
			{
				Debug.LogWarning($"[EnemyManager] {enemyComponent.name} does not implement IEnemy");
			}
		}

		if (remainingEnemies == 0)
		{
			gameManager?.EndEnemyTurn();
		}
	}
}
