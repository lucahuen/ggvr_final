using UnityEngine;
using UnityEngine.Serialization;

namespace Interfaces.UI
{
    public class LifePointManager : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject fullHeartPrefab;
        [SerializeField] private GameObject emptyHeartPrefab;

        [Header("Settings")]
        [SerializeField] private Transform container;
        [SerializeField] private int maxLives = 3;
        [SerializeField] private int currentLives = 3;

        private void Start()
        {
            UpdateHearts();
        }

        /// <summary>
        /// Sets the number of lives.
        /// </summary>
        /// <param name="lives">Integer of changed lives, positive for gaining and negative for losing lives</param>
        public void SetLives(int lives)
        {
            currentLives = Mathf.Clamp(currentLives + lives, 0, maxLives);
            UpdateHearts();
        }

        /// <summary>
        /// Updates the hearts in the UI based on the current lives.
        /// </summary>
        private void UpdateHearts()
        {
            foreach (Transform child in container)
            {
                Destroy(child.gameObject);
            }

            for (var i = 0; i < currentLives; i++)
            {
                Instantiate(fullHeartPrefab, container);
            }

            for (var i = currentLives; i < maxLives; i++)
            {
                Instantiate(emptyHeartPrefab, container);
            }
        }
    }
}