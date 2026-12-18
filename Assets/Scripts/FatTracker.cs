using System;
using UnityEngine;

public class FatTracker : MonoBehaviour
{
    [Header("Player Settings")]
    public string playerName = "Player 1";
    public float caloriesForDeath = 100f;

    [SerializeField] private float currentCalories = 0f;
    public float CurrentCalories => currentCalories;

    public event Action<float> OnCaloriesChanged;

    [Header("References")]
    public WinScreen winScreen;

    private bool hasWon = false;

    private void Start()
    {
        if (winScreen == null)
            winScreen = FindAnyObjectByType<WinScreen>();
    }

    public void AddCalories(float amount)
    {
        if (hasWon) return;

        currentCalories += amount;
        OnCaloriesChanged?.Invoke(currentCalories);

        if (currentCalories >= caloriesForDeath)
        {
            currentCalories = caloriesForDeath;
            OnCaloriesChanged?.Invoke(currentCalories);
            hasWon = true;

            if (winScreen != null)
                winScreen.ShowWinner(playerName);
            else
                Debug.LogWarning("No WinScreen found in the scene!");
        }
    }
}