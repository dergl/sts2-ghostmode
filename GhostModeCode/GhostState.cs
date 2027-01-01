using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using GhostMode.GhostModeCode.Cards;

namespace GhostMode.GhostModeCode;

// The ghost cards of everyone who went down in this fight. Every player's game keeps the same list,
// so it may only change from things that happen in every game (deaths, game actions).
public static class GhostState
{
    private sealed class Ghost
    {
        public readonly List<GhostCard> Hand = [];
        public int DiedInRound;
        public int UsedInRound = -1;
    }

    private static readonly Dictionary<Player, Ghost> All = new();

    public static event Action? Changed;

    public static IEnumerable<Player> Ghosts => All.Keys;

    public static IReadOnlyList<GhostCard> HandOf(Player player) =>
        All.TryGetValue(player, out var ghost) ? ghost.Hand : [];

    // Whether this player has turns as a ghost right now, so the team waits for them to end it.
    // That starts with the turn after they went down, and stops once their cards are gone.
    public static bool TakesPart(Player player)
    {
        if (!All.TryGetValue(player, out var ghost) || !player.Creature.IsDead) return false;
        if (player.Creature.CombatState is not { CurrentSide: CombatSide.Player } combat) return false;

        var extraTurn = CombatManager.Instance.PlayersTakingExtraTurn;
        if (extraTurn.Count > 0 && !extraTurn.Contains(player)) return false;

        var round = combat.RoundNumber;
        return round > ghost.DiedInRound && (ghost.Hand.Count > 0 || ghost.UsedInRound == round);
    }

    public static bool CanUseCards(Player player) =>
        TakesPart(player) && HandOf(player).Count > 0 && !CombatManager.Instance.IsPlayerReadyToEndTurn(player);

    // Called whenever a player goes down.
    public static void Deal(Player player)
    {
        var round = player.Creature.CombatState!.RoundNumber;

        // Cards are dealt once per fight, so used ones stay used.
        if (All.TryGetValue(player, out var known))
        {
            known.DiedInRound = round;
            return;
        }

        var card = (GhostCard)ModelDb.Card<PaleVeil>().ToMutable();
        card.SetAct(player.RunState.CurrentActIndex);

        var ghost = new Ghost { DiedInRound = round };
        ghost.Hand.Add(card);
        All[player] = ghost;

        MainFile.Logger.Info($"{player.NetId} is a ghost");
        Changed?.Invoke();
    }

    // Removes the card from the ghost's hand, if it's there.
    public static GhostCard? Take(Player player, string cardEntry)
    {
        if (!All.TryGetValue(player, out var ghost)) return null;

        var card = ghost.Hand.FirstOrDefault(c => c.Id.Entry == cardEntry);
        if (card == null) return null;

        ghost.Hand.Remove(card);
        ghost.UsedInRound = player.Creature.CombatState!.RoundNumber;
        Changed?.Invoke();
        return card;
    }

    public static void Clear()
    {
        All.Clear();
        Changed?.Invoke();
    }
}
