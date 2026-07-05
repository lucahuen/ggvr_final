/**
 * \brief Defines the contract for enemy turn coordination and active enemy tracking.
*/
public interface IEnemyManager
{
    void playTurn();
    void RegisterEnemy(IEnemy enemy);
    void UnregisterEnemy(IEnemy enemy);
    IEnemy GetEnemyByID(int id);
}