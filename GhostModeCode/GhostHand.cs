using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using GhostMode.GhostModeCode.Cards;

namespace GhostMode.GhostModeCode;

// A ghost's cards sit in its normal hand, so they look and handle like any card, also with a controller.
// They are put there without being drawn, and playing one skips the game's card play, so no relic or
// power counts them.
public static class GhostHand
{
    // Puts the ghost's cards into their hand, unless they are there. Runs in every player's game.
    public static void Fill(Player player)
    {
        var hand = player.PlayerCombatState?.Hand;
        if (hand == null || !player.Creature.IsDead) return;

        foreach (var card in GhostState.HandOf(player))
        {
            if (hand.Cards.Contains(card)) continue;

            // Put in directly: the game refuses to move cards of a dead player, and nothing reacts to this.
            hand.AddInternal(card);
            Show(card);
        }
    }

    // Takes a card out of its owner's hand, also off the screen.
    public static void Remove(GhostCard card)
    {
        if (card.Pile == null) return;

        var ui = NCombatRoom.Instance?.Ui.Hand;
        if (LocalContext.IsMe(card.Owner) && ui?.GetCardHolder(card) != null) ui.Remove(card);
        card.RemoveFromCurrentPile();
    }

    private static void Show(GhostCard card)
    {
        if (!LocalContext.IsMe(card.Owner) || NCombatRoom.Instance is not { } room) return;

        var node = NCard.Create(card);
        if (node == null) return;

        // Comes in from below the screen.
        node.Position = new Vector2(room.Ui.Size.X / 2, room.Ui.Size.Y + 200);
        room.Ui.Hand.Add(node);
        node.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
    }
}

// The game takes all cards from a player who goes down. The ghost's stay out of that. (This also covers
// going down in the middle of a card, where the game takes the cards only once the card is done.)
[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.RemoveDeadPlayerCardsFromCombat))]
public static class KeepGhostCardsPatch
{
    private static void Prefix(Player player)
    {
        GhostState.RememberDeck(player);
        foreach (var card in GhostState.HandOf(player).ToList()) GhostHand.Remove(card);
    }

    private static void Postfix(Player player, ref Task __result) => __result = Then(__result, player);

    private static async Task Then(Task removal, Player player)
    {
        await removal;
        GhostHand.Fill(player);
    }
}

// The game would call a ghost's card unplayable (with only one ally left, or if something forbids playing
// cards). Only Ghost Mode's own rules count.
[HarmonyPatch(typeof(CardModel), nameof(CardModel.CanPlay),
    [typeof(UnplayableReason), typeof(AbstractModel)], [ArgumentType.Out, ArgumentType.Out])]
public static class GhostCanPlayPatch
{
    private static bool Prefix(CardModel __instance, ref UnplayableReason reason, ref AbstractModel? preventer,
        ref bool __result)
    {
        if (__instance is not GhostCard) return true;

        __result = GhostState.CanUseCards(__instance.Owner);
        reason = __result ? UnplayableReason.None : UnplayableReason.BlockedByCardLogic;
        preventer = null;
        return false;
    }
}

// Dragged and aimed like any card, but what gets sent is our own action instead of the game's card play.
// (Swapped here, where it is sent: TryManualPlay is so small that .NET copies it into its callers, which
// would skip a patch on it.)
[HarmonyPatch(typeof(ActionQueueSynchronizer), nameof(ActionQueueSynchronizer.RequestEnqueue))]
public static class GhostPlayPatch
{
    private static void Prefix(ref GameAction action)
    {
        if (action is PlayCardAction { TargetId: { } target } play
            && ModelDb.GetById<CardModel>(play.CardModelId) is GhostCard)
            action = new PlayGhostCardAction(play.Player, play.CardModelId.Entry, target);
    }
}
