using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace GhostMode.GhostModeCode.Cards;

public sealed class AncestralWisdom : GhostCard
{
    public override int FirstAct => 1;

    public override Task Resolve(PlayerChoiceContext choiceContext, Creature target)
    {
        var hand = target.Player!.PlayerCombatState!.Hand.Cards.Where(c => c.IsUpgradable).ToList();
        CardCmd.Upgrade(hand, default);
        return Task.CompletedTask;
    }
}
