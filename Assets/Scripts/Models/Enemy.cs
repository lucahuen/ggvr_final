using System;
using System.Collections;
using UnityEngine;

/**
 * \brief Represents a single enemy that can move on the grid and waits briefly before
 *        completing its attack.
 */
public class Enemy : MonoBehaviour, IEnemy
{
	[SerializeField] private string enemyName;
	[SerializeField] private int enemyID;
	[SerializeField] private ElementType element;
	[SerializeField] private float maxHealth = 1f;
	[SerializeField] private float currentHealth;
	[SerializeField] private float baseDamage;
	[SerializeField] private float attackRange;
	[SerializeField] private float movementSpeed;
	[SerializeField] private AttackType attackType;

	public string EnemyName => enemyName;
	public int EnemyID => enemyID;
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

    /**
     * \brief Fired once when the enemy's health reaches zero, passing this Enemy instance.
    */
    public event Action<Enemy> OnDeath;

    /**
     * \brief Initializes the enemy's stats at runtime. Called by EnemySpawner after instantiation,
     *        overriding any Inspector-set values.
     * \param enemyName Display name of the enemy.
     * \param enemyID ID of the enemy.	 
     * \param element The element type of this enemy.
     * \param maxHealth Maximum health value.
     * \param baseDamage Base damage dealt per attack.
     * \param attackRange Range at which the enemy can attack.
     * \param movementSpeed Movement speed of the enemy.
     * \param attackType The attack pattern used by this enemy.
    */
    public void Initialize(string enemyName, int enemyID, ElementType element, float maxHealth,
                           float baseDamage, float attackRange, float movementSpeed,
                           AttackType attackType)
    {
        this.enemyName = enemyName;
		this.enemyID = enemyID;
        this.element = element;
        this.maxHealth = Mathf.Max(0f, maxHealth);
        this.baseDamage = baseDamage;
        this.attackRange = attackRange;
        this.movementSpeed = movementSpeed;
        this.attackType = attackType;

        currentHealth = this.maxHealth;
    }

	public void TakeDamage(float amount, ElementType attackerElement)
	{
		if (amount <= 0f || IsDead())
			return;

		float damage = amount * ElementEffectiveness.getEffectiveness(attackerElement, element);
		currentHealth = Mathf.Max(0f, currentHealth - damage);

		if (IsDead())
		{
			OnDeath?.Invoke(this);
			Destroy(gameObject);
		}
	}

	public bool IsDead()
	{
		return currentHealth <= 0f;
	}

	/**
	 * \brief Moves this enemy one grid cell closer to the given destination, provided it is
	 *        this enemy's turn to act. Steps along whichever axis (x or y) currently has the
	 *        larger remaining distance to the destination; if that cell isn't available, it
	 *        falls back to stepping along the other axis instead. Does nothing if the enemy
	 *        is already on the destination cell or if no free adjacent cell moves it closer.
	 * \param destination The target grid coordinate to move towards.
	 * \param gridManager The grid manager used to look up the enemy's current position and
	 *        to perform/validate the move.
	*/
	public void MoveTowards(Vector2Int destination, IGridManager gridManager)
	{
		Vector2Int current = gridManager.GetUnitPosition(enemyID);

		if (current == destination)
			return;

		int dx = destination.x - current.x;
		int dy = destination.y - current.y;

		Vector2Int primaryStep;
		Vector2Int secondaryStep;

		if (Mathf.Abs(dx) >= Mathf.Abs(dy))
		{
			primaryStep = new Vector2Int(current.x + Math.Sign(dx), current.y);
			secondaryStep = new Vector2Int(current.x, current.y + Math.Sign(dy));
		}
		else
		{
			primaryStep = new Vector2Int(current.x, current.y + Math.Sign(dy));
			secondaryStep = new Vector2Int(current.x + Math.Sign(dx), current.y);
		}

		Vector2Int next = current;

		if (gridManager.isCellAvailable(primaryStep.x, primaryStep.y))
			next = primaryStep;
		else if (secondaryStep != current && gridManager.isCellAvailable(secondaryStep.x, secondaryStep.y))
			next = secondaryStep;

		if (next != current)
		{
			gridManager.MoveUnitByID(enemyID, next.x, next.y);
			transform.position = gridManager.GetWorldPositionByUnitID(enemyID);
		}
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