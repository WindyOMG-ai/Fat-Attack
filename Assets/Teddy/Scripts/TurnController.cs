using System;
using TMPro;
using UnityEngine;

public class TurnController : MonoBehaviour
{
    public int TurnCount { get; private set; } = 1;

    [Header("UI")]
    public TMP_Text turnCounter;

    [Header("Cameras")]
    public Camera player1Camera;
    public Camera player2Camera;

    private GameObject player1;
    private GameObject player2;

    private Collider player1MouthCol;
    private Collider player2MouthCol;

    private FoodTosser player1Tosser;
    private FoodTosser player2Tosser;

    private FoodController foodController;
    private EffectController effectController;

    public GameObject ControllingPlayer { get; private set; }

    public event Action<int> OnTurnChanged;
    public event Action<GameObject> OnPlayerChanged;

    private void Start()
    {
        foodController = GetComponent<FoodController>();
        effectController = GetComponent<EffectController>();

        player1 = GameObject.FindGameObjectWithTag("Player1");
        player2 = GameObject.FindGameObjectWithTag("Player2");

        if (player1Camera == null)
            player1Camera = player1.GetComponentInChildren<Camera>();

        if (player2Camera == null)
            player2Camera = player2.GetComponentInChildren<Camera>();

        player1MouthCol = GetTrigger(player1);
        player2MouthCol = GetTrigger(player2);

        player1Tosser = player1.GetComponent<FoodTosser>();
        player2Tosser = player2.GetComponent<FoodTosser>();

        SetActivePlayer(player1);
        player1Tosser.foodToToss = foodController.GetRandomFood();

        turnCounter.text = $"Turn: {TurnCount}";
        OnTurnChanged?.Invoke(TurnCount);

        Debug.Log($"Starting Player: {ControllingPlayer.name}");
    }

    public void PassTurn()
    {
        foreach (Food food in FindObjectsByType<Food>())
            Destroy(food.gameObject);


        TurnCount++;
        turnCounter.text = $"Turn: {TurnCount}";
        OnTurnChanged?.Invoke(TurnCount);

        GameObject nextPlayer = (ControllingPlayer == player1) ? player2 : player1;
        SetActivePlayer(nextPlayer);

        Debug.Log($"Turn: {TurnCount} | Controller: {ControllingPlayer.name}");
    }

    private void SetActivePlayer(GameObject activePlayer)
    {
        bool isPlayer1 = (activePlayer == player1);

        player1MouthCol.enabled = !isPlayer1;
        player2MouthCol.enabled = isPlayer1;

        player1Tosser.enabled = isPlayer1;
        player2Tosser.enabled = !isPlayer1;

        player1Camera.enabled = isPlayer1;
        player2Camera.enabled = !isPlayer1;

        ControllingPlayer = activePlayer;

        GameObject randomFood = foodController.GetRandomFood();
        FoodTosser activeTosser = isPlayer1 ? player1Tosser : player2Tosser;
        activeTosser.foodToToss = foodController.GetRandomFood();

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