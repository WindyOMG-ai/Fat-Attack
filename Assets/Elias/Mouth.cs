using System;
using UnityEngine;

public class Mouth : MonoBehaviour
{
    public FatTracker fatTracker;

    public static event Action<Food, Mouth> OnFoodEaten;

    private TurnController turnController;
    private GameObject ownerPlayer;

    private void Awake()
    {
        turnController = FindAnyObjectByType<TurnController>();
        ownerPlayer = fatTracker != null ? fatTracker.gameObject : transform.root.gameObject;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (turnController != null && turnController.ControllingPlayer == ownerPlayer)
            return;

        Food food = other.GetComponentInParent<Food>();

        if (food == null)
            return;

        OnFoodEaten?.Invoke(food, this);

        fatTracker.AddCalories(food.calories);

        Destroy(other.gameObject);
    }
}