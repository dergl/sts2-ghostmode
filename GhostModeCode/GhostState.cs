using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using GhostMode.GhostModeCode.Cards;

namespace GhostMode.GhostModeCode;

// The ghost cards of everyone who is down. Every player's game keeps the same list,
// so it may only change from things that happen in every game (deaths, game actions).
public static class GhostState
{
    private static readonly Dictionary<Player, List<GhostCard>> Hands = new();

    public static event Action? Changed;

    public static IEnumerable<Player> Ghosts => Hands.Keys;

    public static IReadOnlyList<GhostCard> HandOf(Player player) =>
        Hands.TryGetValue(player, out var hand) ? hand : [];

    public static void Deal(Player player)
    {
        // Dealt once per fight, so cards that were used stay used.
        if (Hands.ContainsKey(player)) return;

        var card = (GhostCard)ModelDb.Card<PaleVeil>().ToMutable();
        card.SetAct(player.RunState.CurrentActIndex);
        Hands[player] = [card];
        MainFile.Logger.Info($"{player.NetId} is a ghost");
        Changed?.Invoke();
    }

    // Removes the card from the ghost's hand, if it's there.
    public static GhostCard? Take(Player player, string cardEntry)
    {
        if (!Hands.TryGetValue(player, out var hand)) return null;

        var card = hand.FirstOrDefault(c => c.Id.Entry == cardEntry);
        if (card == null) return null;

        hand.Remove(card);
        Changed?.Invoke();
        return card;
    }

    public static void Clear()
    {
        Hands.Clear();
        Changed?.Invoke();
    }
}
