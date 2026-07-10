using Unity.Android.Gradle;
using UnityEngine;

public class SlimeLifeController : MonoBehaviour
{

    [Header("Health Settings")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("Damage Settings")]
    [SerializeField] private string attackTag = "EnemyAttack";

    private SlimeElementController elementController;
    void Start()
    {
        currentHealth = maxHealth;
        elementController = GetComponent<SlimeElementController>();
    }



    private void OnCollisionEnter(Collision collision)
    {
        // Check if the object that entered our bubble is an enemy bullet
        if (collision.gameObject.CompareTag(attackTag))
        {
            Debug.LogWarning("SlimeLifeController: Collision with Enemy Bullet detected");
            TakeDamage(elementController.GetCurrentElement(), ElementExtensions.GetRandomElement());
            // Destroy the bullet object so it doesn't pass through and hit multiple times
            Destroy(collision.gameObject);
        }
    }


    public void TakeDamage(ElementType slime, ElementType attacker, float baseDamage = 10)
    {
        Debug
            .LogWarning($"SlimeLifeController: TakeDamage called with slime element {slime}, attacker element {attacker}, base damage {baseDamage}");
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


