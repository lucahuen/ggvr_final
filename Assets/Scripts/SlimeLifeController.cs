using Unity.Android.Gradle;
using UnityEngine;

public class SlimeLifeController : MonoBehaviour
{

    [Header("Health Settings")]
    public float maxHealth = 100f;
    private float currentHealth;

    [Header("Damage Settings")]
    public string bulletTag = "EnemyBullet";

    private SlimeElementController elementController;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentHealth = maxHealth;
        elementController = GetComponent<SlimeElementController>();
    }



    private void OnCollisionEnter(Collision collision)
    {
        // Check if the object that entered our bubble is an enemy bullet
        if (collision.gameObject.CompareTag(bulletTag))
        {
            TakeDamage();

            // Destroy the bullet object so it doesn't pass through and hit multiple times
            Destroy(collision.gameObject);
        }
    }

    private float calculateDamageAmount()
    {
        Debug.LogWarning("calculateDamageAmount in SlimeLifeController is not implemented yet");
        // Placeholder for actual damage calculation logic based on the slime's current element
        // For now, we will just return a fixed damage amount
        return 10f; // Example fixed damage amount
    }

    public void TakeDamage()
    {

        float damageAmount = calculateDamageAmount();
        currentHealth -= damageAmount;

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


