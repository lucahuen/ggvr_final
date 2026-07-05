using UnityEngine;
using System.Collections;

public class HealthBarTest : MonoBehaviour
{
    [SerializeField] private HealthBar healthBar;

    private void Start()
    {
        StartCoroutine(TestHealthBar());
    }

    private IEnumerator TestHealthBar()
    {
        while (true)
        {
            float randomPercent = Random.Range(0f, 1f);


            healthBar.SetPercent(randomPercent);


            yield return new WaitForSeconds(1f);
        }
    }
}