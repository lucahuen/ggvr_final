public interface IGameManager
{
    void startGame();
    void endGame();
    void nextWave();
    void nextLevel();
    void enemyTurn();
    void playerTurn();
    void resolveAttacks();
    void startCountdown();
    void slimeWasHit();
}