using System;
using System.Collections;
using UnityEngine;

/**
 * \brief Represents a single enemy that waits briefly before completing its attack.
 */
public class Enemy : MonoBehaviour, IEnemy
{
	[SerializeField] private string enemyName;
	[SerializeField] private ElementType element;
	[SerializeField] private float maxHealth = 1f;
	[SerializeField] private float currentHealth;
	[SerializeField] private float baseDamage;
	[SerializeField] private float attackRange;
	[SerializeField] private float movementSpeed;
	[SerializeField] private AttackType attackType;

	public string EnemyName => enemyName;
	public ElementType Element => element;
	public float MaxHealth => maxHealth;
    public float CurrentHealth
    {
        get => currentHealth;
        set => currentHealth = Mathf.Clamp(value, 0f, maxHealth);
    }
    public float BaseDamage => baseDamage;
	public float AttackRange => attackRange;
	public float MovementSpeed => movementSpeed;
	public AttackType AttackType => attackType;

	private void Awake()
	{
		Initialize();
	}

	public void Initialize()
	{
		maxHealth = Mathf.Max(0f, maxHealth);
		currentHealth = maxHealth;
	}

	public void TakeDamage(float amount, ElementType attackerElement)
	{
		if (amount <= 0f || IsDead())
			return;

		float damage = amount * ElementEffectiveness.getEffectiveness(attackerElement, element);
		currentHealth = Mathf.Max(0f, currentHealth - damage);
	}

	public bool IsDead()
	{
		return currentHealth <= 0f;
	}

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
