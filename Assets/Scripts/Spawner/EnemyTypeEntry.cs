/**
 * \brief Groups all elemental variants of a single enemy type under one named entry.
*/
[System.Serializable]
public class EnemyTypeEntry
{
    public EnemyType enemyType;
    public EnemyVariantEntry[] variants;
}