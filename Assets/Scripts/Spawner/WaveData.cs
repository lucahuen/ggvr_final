using UnityEngine;

/**
 * \brief ScriptableObject asset that defines the composition of a single wave.
 *        Create via: Assets > Create > WaveSystem > WaveData
*/
[CreateAssetMenu(fileName = "WaveData", menuName = "WaveSystem/WaveData")]
public class WaveData : ScriptableObject
{
    public WaveEntry[] entries;
    public float timeBetweenWaves = 3f;
}