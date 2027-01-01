using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace GhostMode.GhostModeCode.Cards;

// An ally gets a copy of a card the ghost still had when going down.
public sealed class Heirloom : GhostCard
{
    public override string? Problem(Creature target) =>
        GhostState.DeckOf(Owner).Count == 0 ? "GHOSTMODE_NO_HEIRLOOM" : null;

    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target)
    {
        var deck = GhostState.DeckOf(Owner);
        // Only to pick from: these never enter the fight.
        var choices = deck.Select(saved =>
        {
            var card = CardModel.FromSerializable(saved);
            card.Owner = Owner;
            return card;
        }).ToList();

        var picked = await Pick(choiceContext, choices, "GHOSTMODE_CHOOSE_HEIRLOOM");
        if (picked == null || target.IsDead || target.CombatState is not { } combat) return;

        var copy = CardModel.FromSerializable(deck[choices.IndexOf(picked)]);
        combat.AddCard(copy, target.Player!);
        CardCmd.ApplyKeyword(copy, CardKeyword.Exhaust);
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, null);
    }
}
