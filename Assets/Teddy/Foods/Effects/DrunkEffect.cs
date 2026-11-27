using UnityEngine;

[CreateAssetMenu(fileName = "DrunkEffect", menuName = "Effects / Drunk Effect")]
public class DrunkEffect : Effect
{
    public override void OnApply(EffectController controller, GameObject targetPlayer)
    {
        if (controller.IsCurrentPlayer(targetPlayer))
        {
            controller.SetDrunkVisuals(true, targetPlayer);
        }
    }

    public override void OnBecameActivePlayer(EffectController controller, GameObject targetPlayer)
    {
        controller.SetDrunkVisuals(true, targetPlayer);
    }

    public override void OnBecameInactivePlayer(EffectController controller, GameObject targetPlayer)
    {
        controller.SetDrunkVisuals(false, targetPlayer);
    }

    public override void OnExpiration(EffectController controller, GameObject targetPlayer)
    {
        controller.SetDrunkVisuals(false, targetPlayer);
    }
}