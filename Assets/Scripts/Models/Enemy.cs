using System;
using System.Collections;
using UnityEngine;

/**
 * \brief Represents a single enemy that waits briefly before completing its attack.
 */
public class Enemy : MonoBehaviour, IEnemy
{
	/**
	 * \brief Start the enemy attack routine.
	 * \param onComplete Callback invoked after the wait finishes.
	 */
	public void attack(Action onComplete)
	{
		StartCoroutine(AttackRoutine(onComplete));
	}

	/**
	 * \brief Waits for a random time between 0 and 5 seconds, then signals completion.
	 * \param onComplete Callback invoked once the wait is over.
	 * \return Coroutine enumerator.
	 */
	private IEnumerator AttackRoutine(Action onComplete)
	{
		float waitTime = UnityEngine.Random.Range(0f, 5f);
		yield return new WaitForSeconds(waitTime);

		Debug.Log($"[Enemy] Attack complete after {waitTime:F2} seconds");
		onComplete?.Invoke();
	}
}
