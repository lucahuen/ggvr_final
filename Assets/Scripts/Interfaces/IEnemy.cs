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
}