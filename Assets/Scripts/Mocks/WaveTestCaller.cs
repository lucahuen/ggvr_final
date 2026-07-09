using UnityEngine;

public class WaveTestCaller : MonoBehaviour
{
    [SerializeField] private WaveManager waveManager;

    private void Start()
    {
        waveManager.StartLevel();
    }
}