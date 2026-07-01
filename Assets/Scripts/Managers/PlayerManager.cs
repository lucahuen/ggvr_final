using UnityEngine;
using UnityEngine.InputSystem;

/**
 * \brief Handles player input during the active player turn.
 */
public class PlayerManager : MonoBehaviour, IPlayerManager
{
	private bool isPlayerTurnActive;
	[SerializeField] private GameManager gameManager;

	/**
	 * \brief Enable player input for the current turn.
	 */
	public void playTurn()
	{
		isPlayerTurnActive = true;
		Debug.Log("[PlayerManager] playTurn called");
	}

	/**
	 * \brief Disable player input for the current turn.
	 */
	public void StopPlayerTurn()
	{
		isPlayerTurnActive = false;
	}

	/**
	 * \brief Polls keyboard input while the player turn is active.
	 */
	private void Update()
	{
		if (!isPlayerTurnActive || Keyboard.current == null)
		{
			return;
		}

		if (Keyboard.current.spaceKey.wasPressedThisFrame)
		{
			Debug.Log("[PlayerManager] Space pressed, ending player turn");
			EndPlayerTurn();
			return;
		}

		if (Keyboard.current.upArrowKey.wasPressedThisFrame)
		{
			Debug.Log("[PlayerManager] Player pressed Up Arrow");
		}

		if (Keyboard.current.downArrowKey.wasPressedThisFrame)
		{
			Debug.Log("[PlayerManager] Player pressed Down Arrow");
		}

		if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
		{
			Debug.Log("[PlayerManager] Player pressed Left Arrow");
		}

		if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
		{
			Debug.Log("[PlayerManager] Player pressed Right Arrow");
		}
	}

	/**
	 * \brief Stop accepting input and notify the game manager that the player turn is done.
	 */
	private void EndPlayerTurn()
	{
		isPlayerTurnActive = false;
		gameManager?.EndPlayerTurn();
	}
}
