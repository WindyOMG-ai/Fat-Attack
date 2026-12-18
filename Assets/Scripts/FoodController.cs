using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class FoodController : MonoBehaviour
{
    public List<GameObject> foods;

    public GameObject GetRandomFood()
    {
        return foods[Random.Range(0, foods.Count)];
    }
}
