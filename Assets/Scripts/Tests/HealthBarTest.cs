using UnityEngine;
using System.Collections;

public class HealthBarTest : MonoBehaviour
{
    [SerializeField] private Enemy enemy;

    private void Start()
    {
        StartCoroutine(TestHealthBar());
    }

    private IEnumerator TestHealthBar()
    {
        while (true)
        {
            float randomNumber = Random.Range(0, (int)enemy.MaxHealth);

            enemy.CurrentHealth = randomNumber;

            Debug.Log(enemy.CurrentHealth);

            yield return new WaitForSeconds(1f);
        }
    }
}