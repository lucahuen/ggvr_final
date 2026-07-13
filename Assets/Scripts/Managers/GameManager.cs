using UnityEngine;
using System;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.Events;

/**
 * \brief Controls turn order, timer state, and phase completion for the game loop.
 *        Also owns the GridManager and initializes the GridView.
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
    [SerializeField] private GridView gridView;
    [SerializeField] private WaveManager waveManager;

    [Header("Grid Settings")]
    [SerializeField] private int gridWidth = 10;
    [SerializeField] private int gridHeight = 10;
    [SerializeField] private Vector3 gridOrigin = Vector3.zero;
    [SerializeField] private float cellSize = 1f;

    [Header("Spawn Points")]
    [SerializeField] private Vector2Int[] spawnPoints;

    private GridManager gridManager;
    private float elapsedTime = 0f;
    private bool isTimerRunning = false;
    private int lastPrintedSecond = -1;
    private float playerTurnTimeRemaining = 15f;
    private Action[] turnActions;
    private int currentTurnIndex = -1;
    private TurnPhase currentPhase = TurnPhase.Resolve;
    private bool isPlayerTurnComplete = false;
    private bool isEnemyTurnComplete = false;
    private Coroutine gameLoopCoroutine;

    /// \brief Exposes the grid to other systems (EnemyManager, Enemy, UI, ...).
    public IGridManager GridManager => gridManager;

    /**
     * \brief Instantiates the GridManager early during the Awake phase to ensure data
     *        is available before View components run their Start logic.
    */
    private void Awake()
    {
        gridManager = new GridManager(gridWidth, gridHeight, gridOrigin, cellSize);
    }

    private void Start()
    {
        if (gridView != null)
        {
            gridView.Init(gridManager);
            gridView.OnCellSelected += HandleCellSelected;
        }

        StartGame();
    }

    /**
     * \brief Called whenever a cell is selected in the GridView.
     * \param pos The grid position that was selected.
    */
    private void HandleCellSelected(Vector2Int pos)
    {
        Vector3 worldPos = gridManager.GetWorldPositionByCell(pos.x, pos.y);
        Debug.Log($"[GameManager] Cell selected: {pos}, world position: {worldPos}");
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

        StartWaveManager();

    }

    private void StartWaveManager()
    {
        ApplySpawnPoints();

        if (waveManager != null)
        {
            waveManager.Init(gridManager);
            waveManager.StartLevel();
        }
        else
            Debug.LogWarning("[MockGameManager] No WaveManager assigned.");
    }

    /**
     * \brief Coroutine that advances through the enemy, player, and resolve phases.
     *        Each phase is explicitly stepped through in order.
     */
    private IEnumerator GameLoop()
    {
        while(true)
        {
            // Enemy phase
            ExecuteNextTurn();
            yield return new WaitUntil(() => isEnemyTurnComplete || !isTimerRunning);

            if (!isTimerRunning)
            {
                yield break;
            }

            // Player phase
            ExecuteNextTurn();
            yield return new WaitUntil(() => isPlayerTurnComplete || !isTimerRunning);

            if (!isTimerRunning)
            {
                yield break;
            }

            // Resolve phase
            ExecuteNextTurn();
            // Resolve is instant; no wait required
        }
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

    private void ApplySpawnPoints()
    {
        if (spawnPoints == null) return;

        foreach (Vector2Int pos in spawnPoints)
            gridManager.SetSpawnPoint(pos.x, pos.y);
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
     * \brief Resolve the current turn. Does NOT advance the turn index itself;
     *        the GameLoop handles that on the next iteration.
     */
    public void ResolvePhase()
    {
        Debug.Log($"[GameManager] Resolving turn");
        currentPhase = TurnPhase.Resolve;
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

    /**
     * \brief Unsubscribes from GridView events to avoid dangling references.
    */
    private void OnDestroy()
    {
        if (gridView != null)
            gridView.OnCellSelected -= HandleCellSelected;
    }
}