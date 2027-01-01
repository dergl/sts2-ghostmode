using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace GhostMode.GhostModeCode.Cards;

public sealed class Reclaim : GhostCard
{
    public override int FirstAct => 1;

    public override string? Problem(Creature target) =>
        target.Player!.PlayerCombatState!.DiscardPile.IsEmpty ? "GHOSTMODE_EMPTY_DISCARD" : null;

    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target)
    {
        var pile = target.Player!.PlayerCombatState!.DiscardPile;
        var picked = await Pick(choiceContext, pile.Cards.ToList(), "GHOSTMODE_CHOOSE_RECLAIM");

        // The card may have moved while the ghost was picking. It still comes back if it was only
        // shuffled into the draw pile.
        if (picked?.Pile?.Type is PileType.Discard or PileType.Draw && !target.IsDead)
            await CardPileCmd.Add(picked, PileType.Hand);
    }
}
