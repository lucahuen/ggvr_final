using UnityEngine;

public class SlimeLifeController : MonoBehaviour
{

    [Header("Health Settings")]
    public float maxHealth = 20;
    private float currentHealth;

    [Header("Damage Settings")]
    [SerializeField] private string attackerTag = "EnemyAttack";

    private SlimeElementController elementController;
    void Start()
    {
        currentHealth = maxHealth;
        elementController = GetComponent<SlimeElementController>();
    }



    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(attackerTag))
        {
            ElementType attackerElement = ElementExtensions.GetRandomElement();
            Debug.LogWarning("SlimeLifeController: Collision with Enemy Bullet detected, " +
                $"THE ELEMENT OF THE ATTACKER IS RANDOM GENERATED ({attackerElement})");
            TakeDamage(elementController.GetCurrentElement(), attackerElement);
            Destroy(collision.gameObject);
        }
    }


    public void TakeDamage(ElementType slime, ElementType attacker, float baseDamage = 10)
    {
        float damageAmount = baseDamage * attacker.GetDamageMultiplierOnAttacking(slime);
        currentHealth -= damageAmount;
        Debug.LogWarning($"SlimeLifeController: Damage taken {damageAmount}, current health {currentHealth}");
        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.LogWarning("Slime Dead, The function is not implemented");
    }
}


