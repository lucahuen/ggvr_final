using UnityEngine;

/**
 * \brief Defines a single spawn instruction within a wave: which enemy type and element,
 *        how many, and how long to wait before spawning this group.
*/
[System.Serializable]
public class WaveEntry
{
    public EnemyType enemyType;
    public ElementType element;
    public int count;
    public float delayBefore;
}