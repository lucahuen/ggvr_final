using System;

/**
 * \brief Defines a single enemy that can attack and report completion.
 */
public interface IEnemy
{
	/**
	 * \brief Start the enemy attack sequence.
	 * \param onComplete Callback invoked when the attack sequence finishes.
	 */
	void attack(Action onComplete);
}
