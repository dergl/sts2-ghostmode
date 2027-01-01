using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using GhostMode.GhostModeCode.Cards;

namespace GhostMode.GhostModeCode;

// The ghost cards of everyone who went down in this fight. Every player's game keeps the same list,
// so it may only change from things that happen in every game (deaths, game actions).
public static class GhostState
{
    // The nth card in a turn adds n times this to the risk: 25, then 50, then 75.
    private const int RiskStep = 25;

    private sealed class Ghost
    {
        public readonly List<GhostCard> Hand = [];
        public int DiedInRound;
        public int UsedInRound = -1;
        public int UsedThatRound;
        public int Risk;
    }

    private static readonly Dictionary<Player, Ghost> All = new();

    // The cards each ghost still had when going down, for Heirloom.
    private static readonly Dictionary<Player, List<SerializableCard>> Decks = new();

    public static event Action? Changed;

#if GHOSTTEST
    // Set by the self-test in every game: ghosts get these cards, whatever the fight and act.
    public static HashSet<string>? DealOnly;
#endif

    public static IEnumerable<Player> Ghosts => All.Keys;

    public static IReadOnlyList<GhostCard> HandOf(Player player) =>
        All.TryGetValue(player, out var ghost) ? ghost.Hand : [];

    // The chance in percent that going down costs something after the fight. Over 100 it can cost twice.
    public static int RiskOf(Player player) => All.TryGetValue(player, out var ghost) ? ghost.Risk : 0;

    // What the next card would add to it.
    public static int NextRiskOf(Player player) =>
        All.ContainsKey(player) && !IsLastFight(player) ? RiskStep * (UsedThisRound(player) + 1) : 0;

    // The run's final boss fight (the second one, if there are two at the end). No price would mean
    // anything after it, so a ghost gets one card per turn there instead.
    public static bool IsLastFight(Player player)
    {
        var run = player.RunState;
        var last = run.Map.SecondBossMapPoint ?? run.Map.BossMapPoint;
        return run.CurrentRoom is CombatRoom { RoomType: RoomType.Boss }
            && run.CurrentActIndex == run.Acts.Count - 1 && run.CurrentMapCoord == last.coord;
    }

    public static bool HasUsedCardThisTurn(Player player) => UsedThisRound(player) > 0;

    private static int UsedThisRound(Player player) =>
        All.TryGetValue(player, out var ghost) && ghost.UsedInRound == player.Creature.CombatState?.RoundNumber
            ? ghost.UsedThatRound
            : 0;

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
        TakesPart(player) && HandOf(player).Count > 0 && !CombatManager.Instance.IsPlayerReadyToEndTurn(player)
        && !(IsLastFight(player) && HasUsedCardThisTurn(player));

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

        var ghost = new Ghost { DiedInRound = round };
        ghost.Hand.AddRange(RandomHand(player));
        All[player] = ghost;

        MainFile.Logger.Info($"{player.NetId} is a ghost with {string.Join(", ", ghost.Hand.Select(c => c.Id.Entry))}");
        Changed?.Invoke();
    }

    public static IReadOnlyList<SerializableCard> DeckOf(Player player) =>
        Decks.TryGetValue(player, out var deck) ? deck : [];

    // Called just before the game takes a dead player's cards: their hand, draw pile and discard pile,
    // without statuses and curses. Sorted, so the choice is the same in every game.
    public static void RememberDeck(Player player)
    {
        if (player.PlayerCombatState is not { } piles) return;

        var cards = piles.Hand.Cards.Concat(piles.DrawPile.Cards).Concat(piles.DiscardPile.Cards)
            .Where(c => c is not GhostCard && c.Type is not (CardType.Status or CardType.Curse))
            .OrderBy(c => c.Id.Entry, StringComparer.Ordinal).ThenBy(c => c.CurrentUpgradeLevel)
            .Select(c => c.ToSerializable())
            .ToList();
        if (cards.Count > 0) Decks[player] = cards;
    }

    // Every card there is, in the order they are shown.
    private static IEnumerable<GhostCard> Cards() =>
    [
        ModelDb.Card<PaleVeil>(),
        ModelDb.Card<Looming>(),
        ModelDb.Card<ColdGrasp>(),
        ModelDb.Card<RattleChains>(),
        ModelDb.Card<Blessing>(),
        ModelDb.Card<Whisper>(),
        ModelDb.Card<Reclaim>(),
        ModelDb.Card<LendSpirit>(),
        ModelDb.Card<Echo>(),
        ModelDb.Card<Heirloom>(),
        ModelDb.Card<AncestralWisdom>()
    ];

    // 3 cards in a normal fight, 4 against an elite, 5 against a boss. Picked from the run's seed, so
    // every game gets the same ones, also when the fight is played again after quitting.
    private static IEnumerable<GhostCard> RandomHand(Player player)
    {
        var run = player.RunState;
        var count = (run.CurrentRoom as CombatRoom)?.RoomType switch
        {
            RoomType.Boss => 5,
            RoomType.Elite => 4,
            _ => 3
        };

        var act = run.CurrentActIndex;
        var pool = Cards().Where(c => c.FirstAct <= act).ToList();
#if GHOSTTEST
        if (DealOnly != null) (pool, count) = (Cards().Where(c => DealOnly.Contains(c.Id.Entry)).ToList(), int.MaxValue);
#endif
        var rng = new Rng(run.Rng.Seed, $"ghost_hand_{player.NetId}_{run.TotalFloor}");
        var combat = player.Creature.CombatState!;
        var picked = new HashSet<GhostCard>();
        while (picked.Count < Math.Min(count, pool.Count)) picked.Add(rng.NextItem(pool)!);

        foreach (var canonical in pool.Where(picked.Contains))
        {
            var card = (GhostCard)combat.CreateCard(canonical, player);
            card.SetAct(act);
            yield return card;
        }
    }

    // Removes the card from the ghost's hand, if it's there, and counts it towards the risk.
    public static GhostCard? Take(Player player, string cardEntry)
    {
        if (!All.TryGetValue(player, out var ghost)) return null;

        var card = ghost.Hand.FirstOrDefault(c => c.Id.Entry == cardEntry);
        if (card == null) return null;

        ghost.Risk += NextRiskOf(player);
        var round = player.Creature.CombatState!.RoundNumber;
        ghost.UsedThatRound = ghost.UsedInRound == round ? ghost.UsedThatRound + 1 : 1;
        ghost.UsedInRound = round;

        ghost.Hand.Remove(card);
        Changed?.Invoke();
        return card;
    }

    public static void Clear()
    {
        GhostCard.ClosePicker();
        All.Clear();
        Decks.Clear();
        Changed?.Invoke();
    }
}
