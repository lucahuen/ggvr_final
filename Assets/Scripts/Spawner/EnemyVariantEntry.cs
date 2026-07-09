using UnityEngine;

/**
 * \brief Maps a single ElementType to its corresponding enemy prefab.
*/
[System.Serializable]
public class EnemyVariantEntry
{
    public ElementType element;
    public GameObject prefab;
}