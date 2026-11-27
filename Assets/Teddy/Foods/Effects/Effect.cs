using UnityEngine;

[CreateAssetMenu(fileName = "Effect", menuName = "Effects / New Effect")]
public class Effect : ScriptableObject
{
    public string effectName;
    public int defaultDuration = 2;

    public virtual void OnApply(EffectController controller, GameObject targetPlayer) { }

    public virtual void OnBecameActivePlayer(EffectController controller, GameObject targetPlayer) { }

    public virtual void OnBecameInactivePlayer(EffectController controller, GameObject targetPlayer) { }

    public virtual void OnExpiration(EffectController controller, GameObject targetPlayer) { }
}