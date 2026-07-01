/**
 * \brief Defines the player turn contract.
 */
public interface IPlayerManager
{
    /** \brief Start the player's turn. */
    void playTurn();
    /** \brief Stop accepting player input for the current turn. */
    void StopPlayerTurn();
}