using UnityEngine;

public class ActiveEffect
{
    public Effect effect;
    public int remainingTurns;

    public ActiveEffect(Effect effect)
    {
        this.effect = effect;
        this.remainingTurns = effect.defaultDuration;
    }
}