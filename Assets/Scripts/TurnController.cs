using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TurnController : MonoBehaviour
{
    public int TurnCount { get; private set; } = 1;

    [Header("UI")]
    public TMP_Text turnCounter;

    [Header("Cameras")]
    public Camera player1Camera;
    public Camera player2Camera;

    [Header("Joy-Con Kastare")]
    public JoyConController joyConController;

    private GameObject player1;
    private GameObject player2;

    private Collider player1MouthCol;
    private Collider player2MouthCol;

    public GameObject ControllingPlayer { get; private set; }

    public event Action<int> OnTurnChanged;
    public event Action<GameObject> OnPlayerChanged;

    private bool isGameOver = false;

    private void Start()
    {
        if (joyConController == null)
            joyConController = FindAnyObjectByType<JoyConController>();

        player1 = GameObject.FindGameObjectWithTag("Player1");
        player2 = GameObject.FindGameObjectWithTag("Player2");

        if (player1 != null)
        {
            if (player1Camera == null)
                player1Camera = player1.GetComponentInChildren<Camera>();
            player1MouthCol = GetTrigger(player1);
        }

        if (player2 != null)
        {
            if (player2Camera == null)
                player2Camera = player2.GetComponentInChildren<Camera>();
            player2MouthCol = GetTrigger(player2);
        }

        SetActivePlayer(player1);

        if (turnCounter != null)
            turnCounter.text = $"Turn: {TurnCount}";

        OnTurnChanged?.Invoke(TurnCount);
        if (ControllingPlayer != null)
            Debug.Log($"Starting Player: {ControllingPlayer.name}");
    }

    private void Update()
    {
        bool rPressed = false;

#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.rKey.wasPressedThisFrame)
        {
            rPressed = true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.R))
        {
            rPressed = true;
        }
#endif

        if (rPressed)
        {
            Debug.Log("[TurnController] R trycktes! Startar om scenen...");
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void PassTurn()
    {
        if (isGameOver) return;

        foreach (Food food in FindObjectsByType<Food>())
            Destroy(food.gameObject);

        TurnCount++;
        if (turnCounter != null)
            turnCounter.text = $"Turn: {TurnCount}";

        OnTurnChanged?.Invoke(TurnCount);

        GameObject nextPlayer = (ControllingPlayer == player1) ? player2 : player1;
        SetActivePlayer(nextPlayer);

        if (ControllingPlayer != null)
            Debug.Log($"Turn: {TurnCount} | Controller: {ControllingPlayer.name}");
    }

    public void OnPlayerExploded(GameObject explodingPlayer)
    {
        if (explodingPlayer == null) return;

        isGameOver = true;

        // Stäng av båda munnarna så spelet inte fortsätter, men rör INTE kamerorna
        if (player1MouthCol != null) player1MouthCol.enabled = false;
        if (player2MouthCol != null) player2MouthCol.enabled = false;

        Debug.Log($"{explodingPlayer.name} nådde 100%! Spelet stoppas utan att byta kamera.");
    }

    private void SetActivePlayer(GameObject activePlayer)
    {
        if (activePlayer == null || isGameOver) return;

        bool isPlayer1 = (activePlayer == player1);

        if (player1MouthCol != null) player1MouthCol.enabled = !isPlayer1;
        if (player2MouthCol != null) player2MouthCol.enabled = isPlayer1;

        if (player1Camera != null) player1Camera.enabled = isPlayer1;
        if (player2Camera != null) player2Camera.enabled = !isPlayer1;

        ControllingPlayer = activePlayer;

        if (joyConController != null)
            joyConController.SetActivePlayer(isPlayer1 ? 0 : 1);

        OnPlayerChanged?.Invoke(ControllingPlayer);
    }

    private Collider GetTrigger(GameObject player)
    {
        foreach (Collider col in player.GetComponentsInChildren<Collider>())
        {
            if (col.isTrigger)
                return col;
        }

        return null;
    }
}