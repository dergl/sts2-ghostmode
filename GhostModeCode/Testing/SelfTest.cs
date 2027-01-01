#if GHOSTTEST
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Runs;

namespace GhostMode.GhostModeCode.Testing;

// Plays by itself in the three windows of mp-test.ps1 -SelfTest. Only built with -p:SelfTest=true,
// and only runs when the game gets --ghosttest <folder>.
//
// Fight 1: A goes down in their own turn, B is later killed by an enemy attack, so there are two ghosts.
// Fight 2: everyone goes down, which has to end the run.
public static class SelfTest
{
    private static string _folder = "";
    private static string _role = "?";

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
            await Play();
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

    private static async Task Play()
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
        var me = players.First(p => LocalContext.IsMe(p));
        var a = players.First(p => p.NetId == 1000);
        var b = players.First(p => p.NetId == 1001);
        var host = players.First(p => p != a && p != b);

        // --- Round 1: A goes down during their own turn ---
        if (me == host) Command(me, "fight CULTISTS_NORMAL");
        await Round(1);
        if (me == a) Command(me, "die");
        await Until("A is a ghost", () => a.Creature.IsDead && GhostState.HandOf(a).Count == 1);
        await Seconds(2);
        Expect(Ready(a) && !GhostState.CanUseCards(a), "A can't use cards in the turn they went down");
        if (me == host || me == b) await EndTurn();

        // --- Round 2: the ghost takes part, and the team waits for them ---
        await Round(2);
        Expect(!Ready(a) && GhostState.CanUseCards(a), "A has a turn as a ghost");
        if (me == host) Command(me, $"damage {b.Creature.CurrentHp - 1} {IndexOf(b)}");
        await Until("B nearly dead", () => b.Creature.CurrentHp == 1);
        await Seconds(1);
        if (me == host || me == b) await EndTurn();
        await Until("living players ready", () => Ready(host) && Ready(b));
        await Seconds(3);
        Expect(CombatRound() == 2 && !Ready(a), "the turn waits for the ghost");
        Screenshot("round2");
        if (me == a)
        {
            await Seconds(2);
            await UseCard(a, host);
        }
        await Until("A's card used", () => GhostState.HandOf(a).Count == 0 && host.Creature.Block == 6);
        Expect(true, "A gave the host 6 Block although the host had ended their turn");
        await Seconds(1);
        if (me == a) await EndTurn();

        // --- Round 3: B was killed by the cultists' attack; A has no cards left ---
        await Round(3);
        Expect(b.Creature.IsDead, "B was killed by an enemy attack");
        Expect(Ready(a), "A has no cards left and doesn't hold up the turn");
        Expect(!Ready(b) && GhostState.CanUseCards(b), "B has a turn as a ghost");
        Screenshot("two-ghosts");
        if (me == b)
        {
            await Seconds(3);
            await EndTurn();
            await Until("B ready", () => Ready(b));
            await Seconds(2);
            await EndTurn(); // the same button undoes it
            await Until("B not ready", () => !Ready(b));
            Expect(true, "a ghost can undo End Turn");
            await Seconds(1);
            await UseCard(b, host);
            await Until("B's card used", () => GhostState.HandOf(b).Count == 0);
            await Seconds(1);
            await EndTurn();
        }
        await Until("B done", () => GhostState.HandOf(b).Count == 0 && Ready(b));
        Expect(host.Creature.Block == 6, "B gave the host 6 Block");
        if (me == host)
        {
            await Seconds(3);
            await EndTurn();
        }

        // --- Round 4: neither ghost has cards, so only the host has to end the turn ---
        await Round(4);
        Expect(Ready(a) && Ready(b), "ghosts without cards don't hold up the turn");
        if (me == host)
        {
            await Seconds(3);
            await EndTurn();
        }
        await Round(5);
        if (me == host) Command(me, "kill all");
        await Until("fight over", () => !CombatManager.Instance.IsInProgress);
        await Seconds(5);
        Expect(a.Creature.CurrentHp > 0 && b.Creature.CurrentHp > 0, "both ghosts are revived after the fight");
        Expect(!GhostState.Ghosts.Any(), "ghost cards are gone after the fight");

        // --- Second fight ---
        if (me == host) Command(me, "fight CULTISTS_NORMAL");
        await Round(1);
        Expect(players.All(p => !Ready(p)) && !GhostState.Ghosts.Any(), "everyone plays normally in the next fight");
        await Seconds(3);
        if (me == b) Command(me, "die");
        await Until("B is a ghost again", () => b.Creature.IsDead && GhostState.HandOf(b).Count == 1);
        Expect(true, "a ghost gets a new card in a new fight");
        await Seconds(2);
        if (me == host) Command(me, "die");
        await Until("host down", () => host.Creature.IsDead);
        await Seconds(2);
        if (me == a) Command(me, "die");
        await Until("run over", () => RunManager.Instance.HasRunEnded);
        Expect(true, "the run ends when the last living player goes down, with ghosts around");
        await Seconds(3);
        Screenshot("game-over");
    }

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

    // Goes through the targeting arrow, like clicking the card and then the ally.
    private static async Task UseCard(Player ghost, Player ally)
    {
        _ = TaskHelper.RunSafely(GhostHandView.Aim(ghost, GhostState.HandOf(ghost)[0], new Vector2(960, 700)));
        await Seconds(0.5);
        NTargetManager.Instance.OnNodeHovered(NCombatRoom.Instance!.GetCreatureNode(ally.Creature)!);
        await Seconds(0.5);
        NTargetManager.Instance.FinishTargeting(false);
    }

    // Same as typing it into the developer console: it runs in every game.
    private static void Command(Player me, string command) =>
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
            new ConsoleCmdGameAction(me, command, CombatManager.Instance.IsInProgress));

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
