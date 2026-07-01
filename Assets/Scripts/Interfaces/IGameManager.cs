/**
 * \brief Defines the game flow contract for starting the game, advancing phases, and ending the game.
 */
public interface IGameManager
{
    /** \brief Start the game loop and initialize turn state. */
    void StartGame();
    /** \brief Begin the enemy phase. */
    void EnemyPhase();
    /** \brief Begin the player phase. */
    void PlayerPhase();
    /** \brief Resolve the current turn. */
    void ResolvePhase();
    /** \brief Advance to the next turn action. */
    void ExecuteNextTurn();
    /** \brief Mark the player turn as complete. */
    void EndPlayerTurn();
    /** \brief Mark the enemy turn as complete. */
    void EndEnemyTurn();
    /**
     * \brief End the game and report the final result.
     * \param result Final game result.
     */
    void EndGame(GameResultType result);
}