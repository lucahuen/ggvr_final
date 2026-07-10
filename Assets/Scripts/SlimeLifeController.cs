using Unity.Android.Gradle;
using UnityEngine;

public class SlimeLifeController : MonoBehaviour
{

    [Header("Health Settings")]
    public float maxHealth = 100f;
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
            Debug.LogWarning("SlimeLifeController: Collision with Enemy Bullet detected, THE ELEMENT OF THE ATTACKER IS RANDOM");
            TakeDamage(elementController.GetCurrentElement(), ElementExtensions.GetRandomElement());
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


