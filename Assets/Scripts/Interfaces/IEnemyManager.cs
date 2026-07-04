/**
 * \brief Defines the enemy turn contract.
 */
public interface IEnemyManager
{
    /** \brief Start the enemy turn. */
    void playTurn();
    void RegisterEnemy(IEnemy enemy);
    void UnregisterEnemy(IEnemy enemy);
}