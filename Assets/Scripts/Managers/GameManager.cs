using UnityEngine;
using System;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.Events;

/**
 * \brief Controls turn order, timer state, and phase completion for the game loop.
 */
public class GameManager : MonoBehaviour, IGameManager
{
    private enum TurnPhase
    {
        Enemy,
        Player,
        Resolve
    }

    [SerializeField] private UnityEvent playerAction;
    [SerializeField] private UnityEvent enemyAction;
    [SerializeField] private PlayerManager playerManager;

    private float elapsedTime = 0f;
    private bool isTimerRunning = false;
    private int lastPrintedSecond = -1;
    private float playerTurnTimeRemaining = 15f;
    private Action[] turnActions;
    private int currentTurnIndex = -1;
    private TurnPhase currentPhase = TurnPhase.Enemy;
    private bool isPlayerTurnComplete = false;
    private bool isEnemyTurnComplete = false;
    private Coroutine gameLoopCoroutine;

    private void Start()
    {
        StartGame();
    }

    private void Update()
    {
        if (isTimerRunning)
        {
            elapsedTime += Time.deltaTime;

            if (currentPhase == TurnPhase.Player)
            {
                playerTurnTimeRemaining -= Time.deltaTime;

                int secondsRemaining = Mathf.CeilToInt(playerTurnTimeRemaining);
                if (secondsRemaining != lastPrintedSecond)
                {
                    Debug.Log($"[GameManager] Player turn time remaining: {secondsRemaining}s");
                    lastPrintedSecond = secondsRemaining;
                }

                if (playerTurnTimeRemaining <= 0f)
                {
                    playerTurnTimeRemaining = 0f;
                    playerManager?.StopPlayerTurn();
                    isPlayerTurnComplete = true;
                }
            }
        }
    }

    /**
     * \brief Initialize the turn loop and start the game timer.
     */
    public void StartGame()
    {
        elapsedTime = 0f;
        lastPrintedSecond = -1;
        playerTurnTimeRemaining = 15f;
        currentTurnIndex = -1;
        currentPhase = TurnPhase.Enemy;
        isPlayerTurnComplete = false;
        isEnemyTurnComplete = false;
        isTimerRunning = true;

        turnActions = new Action[]
        {
            EnemyPhase,
            PlayerPhase,
            ResolvePhase
        };
        
        Debug.Log("Game started - Timer is running!");

        if (gameLoopCoroutine != null)
        {
            StopCoroutine(gameLoopCoroutine);
        }

        gameLoopCoroutine = StartCoroutine(GameLoop());
    }

    /**
     * \brief Coroutine that advances through the enemy, player, and resolve phases.
     */
    private IEnumerator GameLoop()
    {
        ExecuteNextTurn();

        yield return new WaitUntil(() => isEnemyTurnComplete || !isTimerRunning);

        if (!isTimerRunning)
        {
            yield break;
        }

        ExecuteNextTurn();

        yield return new WaitUntil(() => isPlayerTurnComplete || !isTimerRunning);

        if (!isTimerRunning)
        {
            yield break;
        }

        ExecuteNextTurn();
    }

    /**
     * \brief Begin the enemy phase and invoke the configured enemy action.
     */
    public void EnemyPhase()
    {   
        Debug.Log($"[GameManager] Enemy turn");
        currentPhase = TurnPhase.Enemy;
        isEnemyTurnComplete = false;
        enemyAction?.Invoke();
    }

    /**
     * \brief Begin the player phase and reset the player turn timer.
     */
    public void PlayerPhase()
    {
        Debug.Log($"[GameManager] Player turn");
        currentPhase = TurnPhase.Player;
        playerTurnTimeRemaining = 15f;
        lastPrintedSecond = 15;
        isPlayerTurnComplete = false;
        Debug.Log("[GameManager] Player turn time remaining: 15s");
        playerAction?.Invoke();
    }

    /**
     * \brief Resolve the current turn and end the game.
     */
    public void ResolvePhase()
    {
        Debug.Log($"[GameManager] Resolving turn");
        currentPhase = TurnPhase.Resolve;
        EndGame(GameResultType.Win);
    }

    /**
     * \brief Invoke the next action in the turn sequence.
     */
    public void ExecuteNextTurn()
    {
        if (turnActions == null || turnActions.Length == 0)
        {
            return;
        }

        currentTurnIndex++;
        currentTurnIndex %= turnActions.Length;
        turnActions[currentTurnIndex].Invoke();
    }

    /**
     * \brief Mark the player phase as complete so the game loop can continue.
     */
    public void EndPlayerTurn()
    {
        isPlayerTurnComplete = true;
    }

    /**
     * \brief Mark the enemy phase as complete so the game loop can continue.
     */
    public void EndEnemyTurn()
    {
        isEnemyTurnComplete = true;
    }

    /**
     * \brief Stop the timer and log the final result.
     * \param result Final game result.
     */
    public void EndGame(GameResultType result)
    {
        isTimerRunning = false;
        Debug.Log($"[GameManager] Game ended after {elapsedTime:F2} seconds with a result of: {result}");
    }
}