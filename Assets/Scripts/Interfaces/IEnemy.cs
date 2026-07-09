using System.Collections.Generic;
using UnityEngine;

public interface IEnemy
{
    string EnemyName { get; }
    int EnemyID { get; }
    ElementType Element { get; }
    float MaxHealth { get; }
    float CurrentHealth { get; }
    float BaseDamage { get; }
    float AttackRange { get; }
    float MovementSpeed { get; }
    AttackType AttackType { get; }

    void Initialize(string enemyName, int enemyID, ElementType element, float maxHealth,
                    float baseDamage, float attackRange, float movementSpeed, AttackType attackType);
    void TakeDamage(float amount, ElementType attackerElement);
    bool IsDead();
    void attack(System.Action onComplete);
    void MoveTowards(Vector2Int destination, IGridManager gridManager);

    /**
     * \brief Decides and performs this enemy's action for the turn: either attack or move,
     *        never both. Melee enemies move towards the slime until in range, then attack.
     *        Ranged enemies ignore the slime for movement purposes and instead reposition
     *        away from other enemies when one is adjacent, attacking otherwise.
     * \param slimePosition The slime's current grid position.
     * \param otherEnemyPositions Grid positions of every other active enemy (used for spacing).
     * \param gridManager The grid manager used to read/update this enemy's position.
     * \param onComplete Callback invoked once the turn's action has finished.
    */
    void TakeTurn(Vector2Int slimePosition, List<Vector2Int> otherEnemyPositions, IGridManager gridManager, System.Action onComplete);
}