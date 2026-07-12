using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/**
 * \brief Represents a single enemy that can move on the grid and waits briefly before
 *        completing its attack.
 */
public class Enemy : MonoBehaviour, IEnemy, ISpellImpactReceiver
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

	[Header("Combat Presentation")]
	[SerializeField] private HealthBar healthBarPrefab;
	[SerializeField] private Vector3 healthBarLocalPosition = new Vector3(0f, 2.2f, 0f);
	[SerializeField] private Vector3 targetColliderCenter = new Vector3(0f, 0.9f, 0f);
	[SerializeField] private float targetColliderHeight = 1.8f;
	[SerializeField] private float targetColliderRadius = 0.35f;
	[SerializeField] private Vector3 projectileAimLocalPosition = new Vector3(0f, 1.25f, 0f);

	[Header("Character Animation")]
	[SerializeField] private Animator characterAnimator;
	[SerializeField] private AnimationClip idleAnimation;
	[SerializeField] private AnimationClip spawnAnimation;
	[SerializeField] private AnimationClip deathAnimation;
	[SerializeField] private AnimationClip takeDamageAnimation;
	[SerializeField] private AnimationClip slashAnimation;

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
     * \brief Fired whenever the current health changes.
     * The first argument is current health and the second is maximum health.
     */
	public event Action<float, float> OnHealthChanged;

	private AnimatorOverrideController animationOverrideController;
	private AnimationClip overrideBaseClip;
	private bool isDying;

	private void Awake()
	{
		if (currentHealth <= 0f && maxHealth > 0f)
			currentHealth = maxHealth;

		EnsureCombatPresentation();
		InitializeCharacterAnimation();
	}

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
		OnHealthChanged?.Invoke(currentHealth, this.maxHealth);
    }

	public void TakeDamage(float amount, ElementType attackerElement)
	{
		if (amount <= 0f || IsDead())
			return;

		float damage = amount * ElementEffectiveness.GetMultiplier(attackerElement, element);
		currentHealth = Mathf.Max(0f, currentHealth - damage);
		OnHealthChanged?.Invoke(currentHealth, maxHealth);

		Debug.Log(
			$"[Enemy] {enemyName} took {damage:0.##} {attackerElement} damage " +
			$"({currentHealth:0.##}/{maxHealth:0.##}).");

		if (IsDead())
		{
			OnDeath?.Invoke(this);
			StartCoroutine(DeathRoutine());
		}
		else
		{
			PlayTransientAnimation(takeDamageAnimation);
		}
	}

	/**
	 * \brief Applies gameplay data from a spell collision to this enemy.
	 * \param impact Immutable spell type, element, damage, and hit point data.
	 */
	public void ReceiveSpellImpact(SpellImpact impact)
	{
		TakeDamage(impact.BaseDamage, impact.Element);
	}

	public bool IsDead()
	{
		return currentHealth <= 0f;
	}

	private void EnsureCombatPresentation()
	{
		int spellTargetLayer = LayerMask.NameToLayer("SpellTarget");
		int defaultLayer = LayerMask.NameToLayer("Default");

		if (spellTargetLayer >= 0)
			gameObject.layer = spellTargetLayer;

		if (defaultLayer >= 0)
			SetChildLayers(transform, defaultLayer);

		Collider targetCollider = GetComponent<Collider>();

		if (targetCollider == null)
		{
			CapsuleCollider capsule = gameObject.AddComponent<CapsuleCollider>();
			capsule.center = targetColliderCenter;
			capsule.height = Mathf.Max(targetColliderHeight, targetColliderRadius * 2f);
			capsule.radius = Mathf.Max(0.01f, targetColliderRadius);
			targetCollider = capsule;
		}

		HealthBar healthBar = GetComponentInChildren<HealthBar>(includeInactive: true);

		if (healthBar == null && healthBarPrefab != null)
		{
			healthBar = Instantiate(healthBarPrefab, transform);
			healthBar.transform.localPosition = healthBarLocalPosition;
			healthBar.transform.localRotation = Quaternion.identity;
		}

		healthBar?.Bind(this);

		SpellTarget spellTarget = GetComponent<SpellTarget>();

		if (spellTarget == null)
			spellTarget = gameObject.AddComponent<SpellTarget>();

		spellTarget.BindHealthBar(healthBar);

		Transform aimPoint = transform.Find("SpellTargetAimPoint");

		if (aimPoint == null)
		{
			GameObject aimPointObject = new GameObject("SpellTargetAimPoint");
			aimPoint = aimPointObject.transform;
			aimPoint.SetParent(transform, false);
		}

		aimPoint.localPosition = projectileAimLocalPosition;
		spellTarget.BindTargetPoints(aimPoint, transform);

		if (GetComponent<SpellHitFlash>() == null)
			gameObject.AddComponent<SpellHitFlash>();
	}

	/**
	 * \brief Moves every child VFX/model object off the SpellTarget layer. The root capsule
	 *        is intentionally the only collider seen by gaze selection and projectile casts.
	 * \param parent Root transform whose children should use the specified layer.
	 * \param layer Layer assigned to every child object.
	 */
	private static void SetChildLayers(Transform parent, int layer)
	{
		for (int i = 0; i < parent.childCount; i++)
		{
			Transform child = parent.GetChild(i);
			child.gameObject.layer = layer;
			SetChildLayers(child, layer);
		}
	}

	/**
	 * \brief Initializes the existing one-state skeleton controller as a runtime override
	 *        controller, allowing imported FBX clips to be played without changing the model prefab.
	 */
	private void InitializeCharacterAnimation()
	{
		if (characterAnimator == null)
			characterAnimator = GetComponentInChildren<Animator>();

		if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null)
			return;

		AnimationClip[] baseClips = characterAnimator.runtimeAnimatorController.animationClips;

		if (baseClips == null || baseClips.Length == 0)
			return;

		overrideBaseClip = baseClips[0];
		animationOverrideController = new AnimatorOverrideController(
			characterAnimator.runtimeAnimatorController);
		characterAnimator.runtimeAnimatorController = animationOverrideController;

		if (spawnAnimation != null)
			PlayTransientAnimation(spawnAnimation);
		else
			PlayAnimation(idleAnimation);
	}

	/**
	 * \brief Plays a skeleton animation once and restores the idle animation afterward.
	 * \param clip The imported animation clip to play.
	 */
	private void PlayTransientAnimation(AnimationClip clip)
	{
		if (clip == null || animationOverrideController == null)
			return;

		StartCoroutine(PlayTransientAnimationRoutine(clip));
	}

	private IEnumerator PlayTransientAnimationRoutine(AnimationClip clip)
	{
		PlayAnimation(clip);
		yield return new WaitForSeconds(clip.length);

		if (!isDying)
			PlayAnimation(idleAnimation);
	}

	private void PlayAnimation(AnimationClip clip)
	{
		if (clip == null || animationOverrideController == null || overrideBaseClip == null)
			return;

		animationOverrideController[overrideBaseClip.name] = clip;
		characterAnimator.Rebind();
		characterAnimator.Play("Base Layer.anim", 0, 0f);
	}

	private IEnumerator DeathRoutine()
	{
		if (isDying)
			yield break;

		isDying = true;
		GetComponent<SpellTarget>()?.Invalidate();

		Collider targetCollider = GetComponent<Collider>();
		if (targetCollider != null)
			targetCollider.enabled = false;

		if (deathAnimation != null && animationOverrideController != null)
		{
			PlayAnimation(deathAnimation);
			yield return new WaitForSeconds(deathAnimation.length);
		}

		Destroy(gameObject);
	}

	/**
	 * \brief Moves this enemy ONE grid cell closer to the destination using ONLY cardinal
	 *        steps (up, down, left, right). The step is chosen from exactly two candidates:
	 *        a horizontal step and a vertical step. The axis with the larger remaining
	 *        distance is tried first; if blocked, it falls back to the other axis.
	 *        It is impossible for this method to move diagonally.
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

		// These are the ONLY two steps ever considered. Each changes exactly ONE axis.
		Vector2Int horizontalStep = new Vector2Int(current.x + Math.Sign(dx), current.y);
		Vector2Int verticalStep   = new Vector2Int(current.x, current.y + Math.Sign(dy));

		Vector2Int next = current;

		// Try the axis with the larger delta first. Both steps are strictly cardinal.
		if (Mathf.Abs(dx) >= Mathf.Abs(dy))
		{
			if (gridManager.isCellAvailable(horizontalStep.x, horizontalStep.y))
				next = horizontalStep;
			else if (dy != 0 && gridManager.isCellAvailable(verticalStep.x, verticalStep.y))
				next = verticalStep;
		}
		else
		{
			if (gridManager.isCellAvailable(verticalStep.x, verticalStep.y))
				next = verticalStep;
			else if (dx != 0 && gridManager.isCellAvailable(horizontalStep.x, horizontalStep.y))
				next = horizontalStep;
		}

		if (next != current)
		{
			gridManager.MoveUnitByID(enemyID, next.x, next.y);
			transform.position = gridManager.GetWorldPositionByUnitID(enemyID);
		}
	}

	/**
	 * \brief Decides and performs this enemy's action for the turn: either attack or move,
	 *        never both. Dispatches to melee or ranged behaviour based on AttackType.
	 * \param slimePosition The slime's current grid position.
	 * \param otherEnemyPositions Grid positions of every other active enemy (used for spacing).
	 * \param gridManager The grid manager used to read/update this enemy's position.
	 * \param onComplete Callback invoked once the turn's action has finished.
	*/
	public void TakeTurn(Vector2Int slimePosition, List<Vector2Int> otherEnemyPositions, IGridManager gridManager, Action onComplete)
	{
		Vector2Int current = gridManager.GetUnitPosition(enemyID);
		if (current.x < 0 || current.y < 0)
		{
			Debug.LogWarning($"[Enemy] {enemyName} ({enemyID}) could not be found on the grid, skipping its turn.");
			onComplete?.Invoke();
			return;
		}

		if (attackType == AttackType.Melee)
			TakeMeleeTurn(current, slimePosition, gridManager, onComplete);
		else
			TakeRangedTurn(current, slimePosition, otherEnemyPositions, gridManager, onComplete);
	}

	/**
	 * \brief Melee behaviour: attacks if the slime is already within attackRange, otherwise
	 *        moves one cell closer to it. Never does both in the same turn.
	*/
	private void TakeMeleeTurn(Vector2Int current, Vector2Int slimePosition, IGridManager gridManager, Action onComplete)
	{
		int distanceToSlime = ManhattanDistance(current, slimePosition);

		if (distanceToSlime <= attackRange)
		{
			Debug.Log($"[Enemy] {enemyName} ({enemyID}) melee attacks from {current} (distance {distanceToSlime} <= range {attackRange})");
			attack(onComplete);
		}
		else
		{
			Debug.Log($"[Enemy] {enemyName} ({enemyID}) melee moves from {current} towards slime at {slimePosition} (distance {distanceToSlime} > range {attackRange})");
			MoveTowards(slimePosition, gridManager);
			onComplete?.Invoke();
		}
	}

	/**
	 * \brief Ranged behaviour, in priority order:
	 *        1. If another enemy is adjacent (clumped), try to move away from it.
	 *        2. If it can't move away (boxed in), try to attack instead - but only if the
	 *           slime is within attackRange.
	 *        3. If it can neither move away nor attack, it skips its turn entirely.
	 *        4. If not clumped in the first place, behaves like melee: attacks if the slime
	 *           is within attackRange, otherwise moves towards it to get into range.
	 *        Never does more than one of these in the same turn.
	*/
	private void TakeRangedTurn(Vector2Int current, Vector2Int slimePosition, List<Vector2Int> otherEnemyPositions, IGridManager gridManager, Action onComplete)
	{
		int distanceToClosestEnemy = MinManhattanDistance(current, otherEnemyPositions);
		bool isClumped = distanceToClosestEnemy <= 1;

		if (isClumped)
		{
			if (MoveAwayFromNeighbors(current, otherEnemyPositions, gridManager))
			{
				Debug.Log($"[Enemy] {enemyName} ({enemyID}) ranged repositions from {current} to avoid a clump (closest enemy at distance {distanceToClosestEnemy})");
				onComplete?.Invoke();
				return;
			}

			int distanceToSlimeWhileClumped = ManhattanDistance(current, slimePosition);
			if (distanceToSlimeWhileClumped <= attackRange)
			{
				Debug.Log($"[Enemy] {enemyName} ({enemyID}) ranged is boxed in but attacks from {current} (slime within range {attackRange})");
				attack(onComplete);
			}
			else
			{
				Debug.Log($"[Enemy] {enemyName} ({enemyID}) ranged is boxed in and slime is out of range, skipping its turn.");
				onComplete?.Invoke();
			}
			return;
		}

		int distanceToSlime = ManhattanDistance(current, slimePosition);
		if (distanceToSlime <= attackRange)
		{
			Debug.Log($"[Enemy] {enemyName} ({enemyID}) ranged attacks from {current} (distance {distanceToSlime} <= range {attackRange})");
			attack(onComplete);
		}
		else
		{
			Debug.Log($"[Enemy] {enemyName} ({enemyID}) ranged moves from {current} towards slime at {slimePosition} to get into range (distance {distanceToSlime} > range {attackRange})");
			MoveTowards(slimePosition, gridManager);
			onComplete?.Invoke();
		}
	}

	/**
	 * \brief Moves one grid cell - up, down, left, or right, whichever maximizes distance
	 *        to the closest other enemy. Does nothing if no available neighbour improves
	 *        on the current spacing (e.g. boxed in).
	 * \param current This enemy's current grid position.
	 * \param otherEnemyPositions Grid positions of every other active enemy.
	 * \param gridManager The grid manager used to validate and perform the move.
	 * \return True if the enemy actually moved, false if it stayed put.
	*/
	private bool MoveAwayFromNeighbors(Vector2Int current, List<Vector2Int> otherEnemyPositions, IGridManager gridManager)
	{
		Vector2Int[] candidates =
		{
			new Vector2Int(current.x + 1, current.y),
			new Vector2Int(current.x - 1, current.y),
			new Vector2Int(current.x, current.y + 1),
			new Vector2Int(current.x, current.y - 1)
		};

		Vector2Int bestCell = current;
		int bestDistance = MinManhattanDistance(current, otherEnemyPositions);

		foreach (Vector2Int candidate in candidates)
		{
			if (!gridManager.isCellAvailable(candidate.x, candidate.y))
				continue;

			int candidateDistance = MinManhattanDistance(candidate, otherEnemyPositions);
			if (candidateDistance > bestDistance)
			{
				bestDistance = candidateDistance;
				bestCell = candidate;
			}
		}

		if (bestCell != current)
		{
			gridManager.MoveUnitByID(enemyID, bestCell.x, bestCell.y);
			transform.position = gridManager.GetWorldPositionByUnitID(enemyID);
			return true;
		}

		return false;
	}

	/**
	 * \brief The smallest Manhattan (cross-only, no diagonals) distance from a position
	 *        to any position in a list.
	 * \param position The position to measure from.
	 * \param others Positions to measure against.
	 * \return int.MaxValue if the list is empty or null, otherwise the smallest distance found.
	*/
	private static int MinManhattanDistance(Vector2Int position, List<Vector2Int> others)
	{
		if (others == null || others.Count == 0)
			return int.MaxValue;

		int min = int.MaxValue;
		foreach (Vector2Int other in others)
		{
			int distance = ManhattanDistance(position, other);
			if (distance < min)
				min = distance;
		}
		return min;
	}

	/**
	 * \brief Manhattan (cross/orthogonal-only) distance between two grid cells: diagonal
	 *        neighbours are distance 2, not 1, so only up/down/left/right count as adjacent.
	*/
	private static int ManhattanDistance(Vector2Int a, Vector2Int b)
	{
		return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
	}

	/**
	 * \brief Chebyshev (chessboard) distance between two grid cells: treats diagonal
	 *        neighbours as distance 1, same as orthogonal neighbours. Kept for reference
	 *        but no longer used for attack range; Manhattan distance is used instead so
	 *        diagonal tiles are not considered in range.
	*/
	private static int ChebyshevDistance(Vector2Int a, Vector2Int b)
	{
		return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
	}

	/**
	 * \brief Start the enemy attack routine.
	 * \param onComplete Callback invoked after the wait finishes.
	 */
	public void attack(Action onComplete)
	{
		PlayTransientAnimation(slashAnimation);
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
