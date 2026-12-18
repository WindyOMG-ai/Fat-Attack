using System.Collections.Generic;
using UnityEngine;

public class EffectController : MonoBehaviour
{
    [Header("Effect Visuals")]
    public GameObject drunkEffect;

    private List<ActiveEffect> player1Effects = new List<ActiveEffect>();
    private List<ActiveEffect> player2Effects = new List<ActiveEffect>();

    private TurnController turnController;
    private GameObject player1;
    private GameObject player2;

    private void Awake()
    {
        turnController = GetComponent<TurnController>();
    }

    private void OnEnable()
    {
        if (turnController != null)
            turnController.OnPlayerChanged += HandlePlayerSwap;
    }

    private void OnDisable()
    {
        if (turnController != null)
            turnController.OnPlayerChanged -= HandlePlayerSwap;
    }

    private void Start()
    {
        player1 = GameObject.FindGameObjectWithTag("Player1");
        player2 = GameObject.FindGameObjectWithTag("Player2");
    }

    public bool IsCurrentPlayer(GameObject player)
    {
        return turnController.ControllingPlayer == player;
    }

    public void ApplyEffect(Effect newEffect, GameObject targetPlayer)
    {
        List<ActiveEffect> targetList = GetEffectList(targetPlayer);
        if (targetList == null) return;

        ActiveEffect existing = targetList.Find(e => e.effect == newEffect);
        if (existing != null)
        {
            existing.remainingTurns = newEffect.defaultDuration;
            newEffect.OnApply(this, targetPlayer);
            return;
        }

        targetList.Add(new ActiveEffect(newEffect));
        newEffect.OnApply(this, targetPlayer);
    }

    public void TickEffectsForPlayer(GameObject playerEndingTurn)
    {
        List<ActiveEffect> list = GetEffectList(playerEndingTurn);
        if (list == null) return;

        for (int i = list.Count - 1; i >= 0; i--)
        {
            list[i].remainingTurns--;

            if (list[i].remainingTurns <= 0)
            {
                list[i].effect.OnExpiration(this, playerEndingTurn);
                list.RemoveAt(i);
            }
        }
    }

    private void HandlePlayerSwap(GameObject newActivePlayer)
    {
        GameObject previousPlayer = (newActivePlayer == player1) ? player2 : player1;

        foreach (ActiveEffect active in GetEffectList(previousPlayer))
        {
            active.effect.OnBecameInactivePlayer(this, previousPlayer);
        }

        foreach (ActiveEffect active in GetEffectList(newActivePlayer))
        {
            active.effect.OnBecameActivePlayer(this, newActivePlayer);
        }
    }

    public void SetDrunkVisuals(bool isActive, GameObject targetPlayer)
    {
        if (drunkEffect != null)
            drunkEffect.SetActive(isActive);
    }

    private List<ActiveEffect> GetEffectList(GameObject player)
    {
        if (player == player1) return player1Effects;
        if (player == player2) return player2Effects;
        return null;
    }
}