#if GHOSTTEST
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using GhostMode.GhostModeCode.Cards;

namespace GhostMode.GhostModeCode.Testing;

// Plays by itself in the three windows of mp-test.ps1 -SelfTest. Only built with -p:SelfTest=true,
// and only runs when the game gets --ghosttest <folder>.
//
// Fight 1: two ghosts holding every card. Turns, each card, the price and trading with a ghost.
// Fight 2 (elite): death prevention, an extra turn and a forced turn end.
// Fight 3: Reclaim, Heirloom, Ancestral Wisdom and Echo, with the card choice clicked.
// Fight 4: the fight ends while a ghost is still choosing (the end of fight 3).
// Fight 5: the first of two final bosses, with the normal rules.
// Fight 6: the second one, with one card per turn. Then everyone goes down, which has to end the run.
//
// Every window runs the same script. Whoever changes something that others are checking first calls
// Wait(), so the other windows have looked by then.
public static class SelfTest
{
    private static string _folder = "";
    private static string _role = "?";
    private static Player _me = null!, _host = null!, _a = null!, _b = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    public static void Start()
    {
        var folder = CommandLineHelper.GetValue("ghosttest");
        if (folder == null) return;

        _folder = folder;
        _ = TaskHelper.RunSafely(Run());
    }

    private static async Task Run()
    {
        try
        {
            await Join();
            await CardsAndPrice();
            await PreventionAndTurns();
            await CardsWithChoices();
            await FirstOfTwoBosses();
            await EveryoneDown();
            Log("PASSED");
        }
        catch (Exception e)
        {
            Log($"FAILED: {e}");
            Screenshot("failed");
        }

        // The clients leave first, so the host doesn't see an error about lost players.
        await Seconds(_role == "host" ? 5 : 1);
        Tree.Quit();
    }

    private static async Task Join()
    {
        NCharacterSelectScreen? screen = null;
        await Until("character select", () =>
        {
            screen = Find<NCharacterSelectScreen>(Tree.Root);
            return screen != null && screen.IsVisibleInTree();
        });

        var isHost = screen!._lobby.NetService.Type == NetGameType.Host;
        _role = isHost ? "host" : screen._lobby.NetService.NetId == 1000 ? "A" : "B";
        Log("in the lobby");
        await Until("three players", () => screen._lobby.Players.Count == 3);
        await Seconds(3);
        screen.OnEmbarkPressed(null!);

        await Until("run start", () => RunManager.Instance.IsInProgress && NRun.Instance != null);
        await Seconds(8);

        var players = RunManager.Instance.DebugOnlyGetState()!.Players;
        _me = players.First(p => LocalContext.IsMe(p));
        _a = players.First(p => p.NetId == 1000);
        _b = players.First(p => p.NetId == 1001);
        _host = players.First(p => p != _a && p != _b);
    }

    private static async Task CardsAndPrice()
    {
        // A gets two relics that can be lost and an Ancient one, B can hardly lose any max HP.
        await As(_a, "relic ANCHOR", "relic LANTERN", "relic PAELS_EYE");
        await As(_b, "ghostdebug maxhp 3");
        await As(_host, "ghostdebug cards PALE_VEIL,LOOMING,COLD_GRASP,RATTLE_CHAINS,BLESSING,WHISPER,LEND_SPIRIT");
        await Until("setup", () => _a.Relics.Any(r => r is PaelsEye) && _b.Creature.MaxHp == 3
            && GhostState.DealOnly?.Count == 7);
        await Seconds(3);
        var aMaxHp = _a.Creature.MaxHp;
        var aRelics = _a.Relics.Count;

        // --- Round 1: A goes down during their own turn ---
        await As(_host, "fight CULTISTS_NORMAL");
        await Round(1);
        await As(_a, "die");
        await Until("A is a ghost", () => _a.Creature.IsDead && Hand(_a).Count == 7);
        await Seconds(2);
        Expect(Ready(_a) && !GhostState.CanUseCards(_a), "A can't use cards in the turn they went down");
        if (_me == _host || _me == _b) await EndTurn();

        // --- Round 2: the ghost takes part, trading with them doesn't work, and they use everything ---
        await Round(2);
        Expect(!Ready(_a) && GhostState.CanUseCards(_a), "A has a turn as a ghost, their Pael's Eye gave no extra turn");
        await As(_host, $"damage {_b.Creature.CurrentHp - 1} {IndexOf(_b)}");
        await Until("B nearly dead", () => _b.Creature.CurrentHp == 1);
        await Trading();
        if (_me == _host || _me == _b) await EndTurn();
        await Until("living players ready", () => Ready(_host) && Ready(_b));
        await Seconds(3);
        Expect(CombatRound() == 2 && !Ready(_a), "the turn waits for the ghost");

        var enemy = Enemy();
        var cardPlays = CombatManager.Instance.History.CardPlaysStarted.Count();
        Expect(_a.PlayerCombatState!.Hand.Cards.SequenceEqual(Hand(_a)), "the ghost cards are A's hand");
        var strength = enemy.GetPowerAmount<StrengthPower>();
        var handSize = _host.PlayerCombatState!.Hand.Cards.Count;
        var energy = _host.PlayerCombatState.Energy;
        Screenshot("seven-cards");
        if (_me == _a)
        {
            await Seconds(2);
            await UseCard<PaleVeil>(_a, _host.Creature);
            Screenshot("one-card-used");
            await UseCard<Looming>(_a, enemy);
            await UseCard<ColdGrasp>(_a, enemy);
            await UseCard<RattleChains>(_a, enemy);
            await UseCard<Blessing>(_a, _host.Creature);
            await UseCard<Whisper>(_a, _host.Creature);
            await UseCard<LendSpirit>(_a, _host.Creature);
        }
        await Until("A's cards used", () => Hand(_a).Count == 0);
        await Seconds(3);
        Expect(_host.Creature.Block == 6, "Pale Veil: 6 Block for the host, who had ended their turn");
        Expect(enemy.GetPowerAmount<VulnerablePower>() == 1, "Looming: Vulnerable");
        Expect(enemy.GetPowerAmount<WeakPower>() == 1, "Cold Grasp: Weak");
        Expect(enemy.GetPowerAmount<StrengthPower>() == strength - 4, "Rattle Chains: 4 Strength less");
        Expect(_host.Creature.GetPowerAmount<StrengthPower>() == 1
            && _host.Creature.GetPowerAmount<DexterityPower>() == 1, "Blessing: Strength and Dexterity");
        Expect(_host.PlayerCombatState.Hand.Cards.Count == handSize + 1, "Whisper: a card drawn");
        Expect(_host.PlayerCombatState.Energy == energy + 1, "Lend Spirit: an energy");
        Expect(GhostState.RiskOf(_a) == 700, "seven cards in one turn are 700% risk");
        Expect(_a.PlayerCombatState.Hand.Cards.Count == 0
            && CombatManager.Instance.History.CardPlaysStarted.Count() == cardPlays,
            "the cards left A's hand without counting as card plays");
        Screenshot("effects");
        await Wait();
        if (_me == _a) await EndTurn();

        // --- Round 3: B was killed by the cultists' attack; A has no cards left ---
        await Round(3);
        Expect(!enemy.HasPower<RattleChainsPower>(), "the Strength loss ends with the enemy's turn");
        Expect(_b.Creature.IsDead, "B was killed by an enemy attack");
        Expect(Ready(_a), "A has no cards left and doesn't hold up the turn");
        Expect(!Ready(_b) && GhostState.CanUseCards(_b), "B has a turn as a ghost");
        Screenshot("two-ghosts");
        if (_me == _b)
        {
            await Seconds(3);
            await EndTurn();
            await Until("B ready", () => Ready(_b));
            await Seconds(2);
            await EndTurn(); // the same button undoes it
            await Until("B not ready", () => !Ready(_b));
            Expect(true, "a ghost can undo End Turn");
            await Seconds(1);
            await UseCard<PaleVeil>(_b, _host.Creature);
            await UseCard<Looming>(_b, enemy);
            await UseCard<ColdGrasp>(_b, enemy);
            await EndTurn();
        }
        await Until("B done", () => Hand(_b).Count == 4 && Ready(_b));
        await Seconds(2);
        Expect(_host.Creature.Block == 6, "B gave the host 6 Block");
        Expect(GhostState.RiskOf(_b) == 150, "three cards in one turn are 150% risk");
        if (_me == _host)
        {
            await Seconds(3);
            await EndTurn();
        }

        // --- Round 4: B still has cards, A has none ---
        await Round(4);
        Expect(Ready(_a) && !Ready(_b), "a ghost with cards holds up the turn, one without doesn't");
        Expect(GhostState.NextRiskOf(_b) == 25, "a new turn makes the next card cheap again");
        await Wait();
        if (_me == _b) await EndTurn();
        await Until("B ready", () => Ready(_b));
        await Wait();
        if (_me == _host) await EndTurn();
        await Round(5);
        await As(_host, "kill all");
        await Until("fight over", () => !CombatManager.Instance.IsInProgress);
        await Until("price paid", () => _b.Creature.MaxHp == 1 && !_a.Relics.Any(r => r is Anchor or Lantern));
        await Seconds(2);
        Screenshot("price");
        Expect(_a.Relics.Count == aRelics - 2 && _a.Relics.Any(r => r is PaelsEye),
            "A lost both normal relics and kept the starter and the Ancient one");
        Expect(_a.Creature.MaxHp == aMaxHp - 25, "A's other five hits cost 5 max HP each");
        Expect(_b.Creature.MaxHp == 1 && _b.Creature.CurrentHp == 1, "max HP never goes below 1");
        Expect(!GhostState.Ghosts.Any(), "ghost cards are gone after the fight");

        await Seconds(5);
        if (_me == _host)
        {
            // What quitting now and continuing would load.
            var saved = SaveManager.Instance.LoadAndCanonicalizeMultiplayerRunSave(_me.NetId).SaveData!.Players;
            Expect(saved.First(p => p.NetId == 1001).MaxHp == 1
                && saved.First(p => p.NetId == 1000).Relics.All(r => r.Id != ModelDb.Relic<Anchor>().Id),
                "the price is already in the save, quitting doesn't undo it");
        }
    }

    private static async Task PreventionAndTurns()
    {
        await As(_a, "relic remove PAELS_EYE", "ghostdebug maxhp 200", "potion FAIRY_IN_A_BOTTLE");
        await As(_b, "ghostdebug maxhp 200");
        await As(_host, "ghostdebug cards random", "ghostdebug maxhp 200", "relic LIZARD_TAIL");
        await Until("setup", () => _a.Potions.Any(p => p is FairyInABottle) && _host.Relics.Any(r => r is LizardTail)
            && _a.Creature.MaxHp == 200 && _b.Creature.MaxHp == 200 && _host.Creature.MaxHp == 200);
        await Seconds(3);
        var bRelics = _b.Relics.Count;

        await As(_host, "fight BYGONE_EFFIGY_ELITE");
        await Round(1);
        await As(_a, "die");
        await Until("Fairy used", () => !_a.Potions.Any(p => p is FairyInABottle));
        await Seconds(3);
        Expect(!_a.Creature.IsDead && !GhostState.Ghosts.Contains(_a), "Fairy in a Bottle: A lives, no ghost cards");
        await As(_host, "die");
        await Until("Lizard Tail used", () => _host.Relics.OfType<LizardTail>().Any(r => r.WasUsed));
        await Seconds(3);
        Expect(!_host.Creature.IsDead && !GhostState.Ghosts.Contains(_host), "Lizard Tail: the host lives, no ghost cards");
        await As(_b, "die");
        await Until("B is a ghost", () => _b.Creature.IsDead && Hand(_b).Count > 0);
        await Seconds(2);
        Expect(Hand(_b).Count == 4, "4 cards against an elite");
        Log($"B's elite hand: {string.Join(", ", Hand(_b).Select(c => c.Id.Entry))}");
        if (_me == _a || _me == _host) await EndTurn();

        // --- Round 2: the host takes an extra turn ---
        await Round(2);
        Expect(!Ready(_b) && GhostState.CanUseCards(_b), "B takes part");
        await As(_host, "relic PAELS_EYE");
        await Until("host has Pael's Eye", () => _host.Relics.Any(r => r is PaelsEye));
        await Seconds(2);
        if (_me == _a || _me == _b) await EndTurn();
        await Until("A and B ready", () => Ready(_a) && Ready(_b));
        await Seconds(2);
        if (_me == _host) await EndTurn();
        await Until("extra turn", () => CombatManager.Instance.PlayersTakingExtraTurn.Contains(_host));
        await Seconds(6);
        Expect(CombatRound() == 2 && Ready(_b) && !GhostState.CanUseCards(_b) && Ready(_a),
            "the ghost stays out of another player's extra turn");
        await Wait();
        if (_me == _host) await EndTurn();

        // --- Round 3: Void Form ends A's turn for them ---
        await Round(3);
        Expect(!Ready(_b) && GhostState.CanUseCards(_b), "the ghost takes part again after the extra turn");
        await As(_a, "card VOID_FORM");
        await Until("A holds Void Form", () => _a.PlayerCombatState!.Hand.Cards.Any(c => c is VoidForm));
        await Seconds(2);
        if (_me == _a) _a.PlayerCombatState!.Hand.Cards.First(c => c is VoidForm).TryManualPlay(null);
        await Until("A's turn is ended", () => Ready(_a));
        await Seconds(3);
        Expect(!CombatManager.Instance.CanUnEndTurn(_a) && !Ready(_b) && GhostState.CanUseCards(_b),
            "Void Form ends only A's turn, the ghost keeps theirs");
        await Wait();
        if (_me == _b) await EndTurn();
        await Until("B ready", () => Ready(_b));
        await Seconds(2);
        if (_me == _host) await EndTurn();

        await Round(4);
        Expect(!Ready(_a) && GhostState.CanUseCards(_b), "back to normal after Void Form");
        await Wait();
        await As(_host, "kill all");
        await Until("fight over", () => !CombatManager.Instance.IsInProgress);
        await Seconds(8);
        Expect(_b.Creature.MaxHp == 200 && _b.Relics.Count == bRelics, "a ghost who used no cards pays nothing");
    }

    private static async Task CardsWithChoices()
    {
        await As(_host, "relic remove PAELS_EYE", "ghostdebug cards RECLAIM,HEIRLOOM,ANCESTRAL_WISDOM,ECHO",
            "ghostdebug maxhp 200");
        await Until("setup", () => !_host.Relics.Any(r => r is PaelsEye) && GhostState.DealOnly?.Count == 4);
        await Seconds(3);

        await As(_host, "fight CULTISTS_NORMAL");
        await Round(1);
        await As(_a, "card SHRUG_IT_OFF", "card WOUND");
        await Until("A holds them", () => _a.PlayerCombatState!.Hand.Cards.Any(c => c is Wound));
        await Seconds(2);
        var piles = _a.PlayerCombatState!;
        var deck = piles.Hand.Cards.Concat(piles.DrawPile.Cards).Concat(piles.DiscardPile.Cards)
            .Count(c => c.Type is not (CardType.Status or CardType.Curse));
        await Wait();
        await As(_a, "die");
        await Until("A is a ghost", () => _a.Creature.IsDead && Hand(_a).Count == 4);
        var remembered = GhostState.DeckOf(_a).Select(c => c.Id!.Entry).ToList();
        Expect(remembered.Count == deck && remembered.Contains("SHRUG_IT_OFF") && !remembered.Contains("WOUND"),
            $"A's {deck} cards are remembered, without the Wound");
        if (_me == _host || _me == _b) await EndTurn();

        // --- Round 2 ---
        await Round(2);
        await Wait();
        // Drawing one card more than the draw pile holds shuffles the discard pile back into it.
        if (_me == _host)
        {
            var mine = _host.PlayerCombatState!;
            var toDraw = mine.DrawPile.Cards.Count + 1;
            foreach (var id in mine.Hand.Cards.Select(c => c.Id.Entry).ToList()) await As(_host, $"remove_card {id}");
            await As(_host, $"draw {toDraw}");
        }
        await Until("host's discard pile empty", () => _host.PlayerCombatState!.DiscardPile.IsEmpty);
        await Seconds(2);
        if (_me == _a)
        {
            await TryUseCard(Hand(_a).OfType<Reclaim>().First(), _host.Creature);
            Screenshot("empty-discard");
        }
        await Seconds(8);
        Expect(Hand(_a).Count == 4 && GhostState.RiskOf(_a) == 0,
            "Reclaim on an empty discard pile isn't used up");

        await As(_host, "card DEFEND_IRONCLAD");
        await Until("host holds a Defend", () => _host.PlayerCombatState!.Hand.Cards.Any(c => c.Id.Entry == "DEFEND_IRONCLAD"));
        await Seconds(2);
        var wanted = _b.PlayerCombatState!.DiscardPile.Cards[^1];
        var discarded = _b.PlayerCombatState.DiscardPile.Cards.Count;
        await Wait();
        if (_me == _a)
        {
            await UseCard<Reclaim>(_a, _b.Creature);
            await ChooseCard(c => c == wanted, "reclaim-choice");
            await Seconds(2);
            await UseCard<Heirloom>(_a, _host.Creature);
            await ChooseCard(c => c.Id.Entry == "SHRUG_IT_OFF", "heirloom-choice");
            await Seconds(2);
            await UseCard<AncestralWisdom>(_a, _host.Creature);
            await UseCard<Echo>(_a, _host.Creature);
        }
        await Until("A's cards used", () => Hand(_a).Count == 0 && _host.Creature.HasPower<DuplicationPower>());
        await Seconds(3);
        Expect(_b.PlayerCombatState.Hand.Cards.Contains(wanted)
            && _b.PlayerCombatState.DiscardPile.Cards.Count == discarded - 1, "Reclaim: B has the chosen card back");
        var hand = _host.PlayerCombatState!.Hand.Cards;
        var heirloom = hand.First(c => c.Id.Entry == "SHRUG_IT_OFF");
        Expect(heirloom.Owner == _host && heirloom.Keywords.Contains(CardKeyword.Exhaust),
            "Heirloom: the host holds a Shrug It Off that exhausts");
        Expect(hand.Any(c => c.IsUpgraded) && !hand.Any(c => c.IsUpgradable), "Ancestral Wisdom: the hand is upgraded");
        Expect(GhostState.RiskOf(_a) == 250, "four cards in one turn are 250% risk");
        Screenshot("new-cards");
        var defend = hand.First(c => c.Id.Entry == "DEFEND_IRONCLAD");
        var block = _host.Creature.Block;
        var each = defend.DynamicVars.Block.IntValue;
        await Wait();

        if (_me == _host) defend.TryManualPlay(null);
        await Until("Defend played", () => !hand.Contains(defend));
        await Seconds(4);
        Expect(_host.Creature.Block == block + 2 * each && !_host.Creature.HasPower<DuplicationPower>(),
            $"Echo: Defend was played twice ({block} + 2 x {each} Block)");
        await Wait();
        if (_me == _host) heirloom.TryManualPlay(null);
        await Until("heirloom played", () => _host.PlayerCombatState.ExhaustPile.Cards.Contains(heirloom));
        Expect(true, "the heirloom was exhausted");
        await Seconds(4);

        // --- The fight ends while B, the next ghost, is still choosing ---
        await As(_b, "die");
        await Until("B is a ghost", () => _b.Creature.IsDead && Hand(_b).Count == 4);
        await Seconds(3);
        if (_me == _a || _me == _host) await EndTurn();
        await Round(3);
        await Wait();
        if (_me == _b)
        {
            await UseCard<Heirloom>(_b, _host.Creature);
            await Until("B's card choice", () => Find<NSimpleCardSelectScreen>(Tree.Root) != null);
        }
        await Seconds(6);
        await As(_host, "kill all");
        await Until("fight over", () => !CombatManager.Instance.IsInProgress);
        await Seconds(8);
        Screenshot("fight-ended-while-choosing");
        Expect(Find<NSimpleCardSelectScreen>(Tree.Root) == null, "the card choice closed when the fight ended");
        await As(_host, "ghostdebug cards random");
        await Seconds(3);
    }

    // Drops a ghost card on a target, whether or not that does anything.
    private static async Task TryUseCard(GhostCard card, Creature target)
    {
        var hand = NCombatRoom.Instance!.Ui.Hand;
        hand.StartCardPlay((NHandCardHolder)hand.GetCardHolder(card)!, false);
        await Seconds(0.5);
        hand._currentCardPlay!.TryPlayCard(target);
        if (NTargetManager.Instance.IsInSelection) NTargetManager.Instance.FinishTargeting(true);
        await Seconds(2);
    }

    // Clicks a card on the game's card choice screen.
    private static async Task ChooseCard(Func<CardModel, bool> wanted, string screenshot)
    {
        NSimpleCardSelectScreen? screen = null;
        await Until("card choice", () => (screen = Find<NSimpleCardSelectScreen>(Tree.Root)) != null);
        await Seconds(2);
        Screenshot(screenshot);
        var holder = Find<NCardGrid>(screen!)!.CurrentlyDisplayedCardHolders.First(h => wanted(h.CardModel));
        await Click(holder.Hitbox);
        await Until("choice closed", () => Find<NSimpleCardSelectScreen>(Tree.Root) == null);
    }

    private static async Task Click(Control control)
    {
        var at = control.GetGlobalTransformWithCanvas() * (control.Size / 2);
        var view = control.GetViewport();
        view.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
        await Seconds(0.3);
        view.PushInput(new InputEventMouseButton
            { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at }, true);
        await Seconds(0.1);
        view.PushInput(new InputEventMouseButton
            { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at }, true);
    }

    private static async Task FirstOfTwoBosses()
    {
        await As(_host, "ghostdebug twobosses", "ghostdebug cards PALE_VEIL,BLESSING,ECHO", "ghostdebug maxhp 200");
        await As(_a, "ghostdebug maxhp 200");
        await As(_b, "ghostdebug maxhp 200");
        await Until("setup", () => _a.Creature.MaxHp == 200 && _b.Creature.MaxHp == 200 && _host.Creature.MaxHp == 200);
        await Wait();
        await As(_host, "act 3");
        var run = _me.RunState;
        await Until("act 3 with two bosses", () => run.CurrentActIndex == 2 && run.Map.SecondBossMapPoint != null);
        await Seconds(10);

        await As(_host, "ghostdebug boss first");
        await Round(1);
        await As(_a, "die");
        await Until("A is a ghost", () => _a.Creature.IsDead && Hand(_a).Count == 3);
        if (_me == _host || _me == _b) await EndTurn();
        await Round(2);
        Expect(!GhostState.IsLastFight(_a), "the first of two final bosses isn't the last fight");
        await Wait();
        if (_me == _a)
        {
            await UseCard<PaleVeil>(_a, _host.Creature);
            await UseCard<Blessing>(_a, _host.Creature);
        }
        await Until("two cards used", () => Hand(_a).Count == 1);
        await Seconds(3);
        Expect(GhostState.RiskOf(_a) == 75 && GhostState.CanUseCards(_a),
            "normal rules there: two cards in a turn, 75% risk");
        await Wait();
        for (var i = 0; i < 4 && CombatManager.Instance.IsInProgress; i++)
        {
            await As(_host, "kill all");
            await Seconds(5);
        }
        await Until("fight over", () => !CombatManager.Instance.IsInProgress);
        await Seconds(8);
        // A was revived with 1 HP and has to live through the start of the next fight.
        await As(_host, "ghostdebug cards random");
        await As(_a, "ghostdebug maxhp 200");
        await Until("A healed", () => _a.Creature.CurrentHp == 200);
        await Seconds(3);
    }

    private static async Task EveryoneDown()
    {
        await Wait();
        await As(_b, "ghostdebug maxhp 1");
        await Until("B nearly dead", () => _b.Creature.MaxHp == 1);
        await Wait();
        await As(_host, "ghostdebug boss second");
        await Round(1);
        await As(_b, "card BLOODLETTING");
        await Until("B holds Bloodletting", () => _b.PlayerCombatState!.Hand.Cards.Any(c => c is Bloodletting));
        await Wait();
        if (_me == _b) _b.PlayerCombatState!.Hand.Cards.First(c => c is Bloodletting).TryManualPlay(null);
        await Until("B is a ghost", () => _b.Creature.IsDead && Hand(_b).Count > 0);
        await Seconds(3);
        Expect(Hand(_b).Count == 5, "5 cards against a boss");
        Expect(_b.PlayerCombatState!.Hand.Cards.SequenceEqual(Hand(_b)),
            "B went down in the middle of their own card and still holds the ghost cards");
        Screenshot("boss-ghost");

        // One card per turn here, and no price.
        Expect(GhostState.IsLastFight(_b), "the second boss is the last fight");
        await Wait();
        if (_me == _a || _me == _host) await EndTurn();
        await Round(2);
        var usable = Hand(_b).Where(c => c is not (Reclaim or Heirloom)).Take(2).ToList();
        Creature TargetOf(GhostCard card) => card.TargetType == TargetType.AnyEnemy ? Enemy() : _host.Creature;
        await Wait();
        if (_me == _b)
        {
            await UseCard(_b, usable[0], TargetOf(usable[0]));
            await TryUseCard(usable[1], TargetOf(usable[1]));
            Screenshot("last-fight");
        }
        await Seconds(10);
        Expect(Hand(_b).Count == 4 && !GhostState.CanUseCards(_b), "a second card in the same turn isn't possible");
        Expect(GhostState.RiskOf(_b) == 0, "no risk in the last fight");
        await Wait();
        await EndTurn();
        await Round(3);
        await Wait();
        if (_me == _b) await UseCard(_b, usable[1], TargetOf(usable[1]));
        await Until("second card used", () => Hand(_b).Count == 3);
        Expect(true, "the next turn allows one card again");
        await Wait();
        await As(_host, "die");
        await Until("host is a ghost", () => _host.Creature.IsDead && Hand(_host).Count > 0);
        await Seconds(2);
        await As(_a, "die");
        await Until("run over", () => RunManager.Instance.HasRunEnded);
        Expect(true, "the run ends when the last living player goes down, with ghosts around");
        await Seconds(3);
        Screenshot("game-over");
    }

    // Only if CoopTrade is loaded too. By reflection, GhostMode doesn't depend on it.
    private static async Task Trading()
    {
        var coopTrade = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "CoopTrade");
        if (coopTrade == null)
        {
            Log("skipped: CoopTrade isn't loaded, trading not tested");
            return;
        }

        Type Type(string name) => coopTrade.GetType($"CoopTrade.CoopTradeCode.{name}", true)!;
        string? Problem(string method, params object[] args) =>
            (string?)Type("Trade").GetMethod(method)!.Invoke(null, args);
        void Send(string action, params object[] args) => RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
            (GameAction)Activator.CreateInstance(Type(action), args)!);

        await As(_host, "potion BLOCK_POTION");
        await Until("host has a potion", () => _host.Potions.Any(p => p is BlockPotion));
        await Seconds(2);
        var potion = _host.Potions.First(p => p is BlockPotion);
        var slot = _host.PotionSlots.ToList().IndexOf(potion);
        var (hostGold, aGold, bGold, energy) = (_host.Gold, _a.Gold, _b.Gold, _host.PlayerCombatState!.Energy);

        Expect(Problem("GoldProblem", _host, _a, 10, 20) == "They are down", "no gold to a ghost");
        Expect(Problem("GoldProblem", _a, _host, 10, 20) == "You are down", "no gold from a ghost");
        Expect(Problem("EnergyProblem", _host, _a, 1, 0) == "They are down", "no energy to a ghost");
        Expect(Problem("EnergyProblem", _a, _host, 1, 0) == "You are down", "no energy from a ghost");
        Expect(Problem("PotionProblem", _a, potion, 0) == "Not while someone is down", "no potion to a ghost");

        // The trades themselves, and one between living players to see that sending works at all.
        await Seconds(2);
        if (_me == _host)
        {
            Send("SendGoldAction", _host, _a.NetId, 10, 0, true);
            Send("SendEnergyAction", _host, _a.NetId, 1, 0);
            Send("SendGoldAction", _host, _b.NetId, 10, 0, true);
        }
        if (_me == _a)
        {
            Send("SendGoldAction", _a, _host.NetId, 10, 0, true);
            Send("AcceptPotionAction", _a, _host.NetId, slot, potion.Id.Entry, 0, true);
        }
        await Until("the living trade", () => _b.Gold > bGold);
        await Seconds(4);
        Expect(_host.Gold == hostGold - 10 && _a.Gold == aGold && _host.PlayerCombatState.Energy == energy
            && _host.Potions.Contains(potion) && !_a.Potions.Any(p => p is BlockPotion),
            "trades with a ghost are cancelled, the one between living players went through");
    }

    private static IReadOnlyList<GhostCard> Hand(Player player) => GhostState.HandOf(player);

    private static Creature Enemy() => CombatManager.Instance.DebugOnlyGetState()!.Enemies[0];

    private static int CombatRound() => CombatManager.Instance.DebugOnlyGetState()?.RoundNumber ?? 0;

    private static async Task Round(int round)
    {
        await Until($"round {round}", () =>
            CombatManager.Instance.IsInProgress && CombatRound() == round &&
            CombatManager.Instance.DebugOnlyGetState()!.CurrentSide == CombatSide.Player &&
            RunManager.Instance.ActionQueueSynchronizer.CombatState == ActionSynchronizerCombatState.PlayPhase);
        await Seconds(4);
    }

    private static bool Ready(Player player) => CombatManager.Instance.IsPlayerReadyToEndTurn(player);

    private static int IndexOf(Player player) =>
        CombatManager.Instance.DebugOnlyGetState()!.Creatures.ToList().IndexOf(player.Creature);

    // Presses the real End Turn button, which has to be enabled.
    private static async Task EndTurn()
    {
        var button = Find<NEndTurnButton>(Tree.Root)!;
        await Until("End Turn button enabled", () => button._state == NEndTurnButton.State.Enabled);
        button.CallReleaseLogic();
    }

    private static Task UseCard<T>(Player ghost, Creature target) where T : GhostCard =>
        UseCard(ghost, Hand(ghost).OfType<T>().First(), target);

    // Picks the card up from the real hand and drops it on the target, as the mouse would.
    private static async Task UseCard(Player ghost, GhostCard card, Creature target)
    {
        var hand = NCombatRoom.Instance!.Ui.Hand;
        await Until($"{card.Id.Entry} in hand", () => hand.GetCardHolder(card) != null && !hand.InCardPlay);
        // A real mouse over the window can drop the card again, so it is picked up until that works.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Until($"{card.Id.Entry} free to pick up", () => !hand.InCardPlay);
            hand.StartCardPlay((NHandCardHolder)hand.GetCardHolder(card)!, false);
            await Seconds(0.5);
            if (hand._currentCardPlay is not { } play || !GodotObject.IsInstanceValid(play)) continue;
            play.TryPlayCard(target);
            break;
        }
        if (NTargetManager.Instance.IsInSelection) NTargetManager.Instance.FinishTargeting(true);
        await Until($"{card.Id.Entry} used", () => !Hand(ghost).Contains(card));
        await Seconds(1);
        if (hand.GetCardHolder(card) != null) throw new InvalidOperationException("a used card stayed on screen");
    }

    // The player's own window types the commands into the developer console, which runs them in every game.
    private static async Task As(Player player, params string[] commands)
    {
        if (_me != player) return;

        foreach (var command in commands)
        {
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
                new ConsoleCmdGameAction(player, command, CombatManager.Instance.IsInProgress));
            await Seconds(0.7);
        }
    }

    private static Task Wait() => Seconds(3);

    private static void Expect(bool condition, string what)
    {
        if (!condition) throw new InvalidOperationException($"expected: {what}");
        Log($"ok: {what}");
    }

    private static async Task Seconds(double seconds) =>
        await Tree.ToSignal(Tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static async Task Until(string what, Func<bool> condition)
    {
        for (var i = 0; i < 360; i++)
        {
            if (condition()) return;
            await Seconds(0.25);
        }

        throw new TimeoutException($"waited for: {what}");
    }

    private static T? Find<T>(Node node) where T : Node =>
        node as T ?? node.GetChildren().Select(Find<T>).FirstOrDefault(found => found != null);

    private static void Screenshot(string name) =>
        Tree.Root.GetTexture().GetImage().SavePng($"{_folder}/{_role}-{name}.png");

    private static void Log(string message) => MainFile.Logger.Info($"[ghosttest] {_role}: {message}");
}
#endif
