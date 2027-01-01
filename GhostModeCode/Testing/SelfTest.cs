#if GHOSTTEST
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Runs;

namespace GhostMode.GhostModeCode.Testing;

// Plays one fight by itself in both windows of mp-test.ps1: the client goes down and uses Pale Veil
// on the host. Only built with -p:SelfTest=true, and only runs when the game gets --ghosttest <folder>.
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
        TaskHelper.RunSafely(Run());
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

        // The client leaves first, so the host doesn't see an error about a lost host.
        await Seconds(_role == "client" ? 1 : 4);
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
        _role = isHost ? "host" : "client";
        Log("in the lobby");
        await Until("both players", () => screen._lobby.Players.Count == 2);
        await Seconds(2);
        screen.OnEmbarkPressed(null!);

        await Until("run start", () => RunManager.Instance.IsInProgress && NRun.Instance != null);
        await Seconds(8);

        var players = RunManager.Instance.DebugOnlyGetState()!.Players;
        var me = players.First(p => LocalContext.IsMe(p));
        var other = players.First(p => p != me);
        var (ghost, ally) = isHost ? (other, me) : (me, other);

        if (isHost) Command(me, "fight CULTISTS_NORMAL");
        await Until("play phase", PlayPhase);
        await Seconds(4);

        if (!isHost) Command(me, "die");
        await Until("ghost hand", () => ghost.Creature.IsDead && GhostState.HandOf(ghost).Count == 1);
        await Seconds(3);
        Screenshot("ghost");

        if (!isHost)
        {
            var card = GhostState.HandOf(me)[0];
            _ = TaskHelper.RunSafely(GhostHandView.Aim(me, card, new Vector2(960, 700)));
            await Seconds(0.5);
            NTargetManager.Instance.OnNodeHovered(NCombatRoom.Instance!.GetCreatureNode(ally.Creature)!);
            await Seconds(0.5);
            Screenshot("aim");
            NTargetManager.Instance.FinishTargeting(false);
        }

        await Until("block", () => ally.Creature.Block > 0 && GhostState.HandOf(ghost).Count == 0);
        Log($"ally block {ally.Creature.Block}");
        await Seconds(2);
        Screenshot("used");

        if (isHost) Command(me, "kill all");
        await Until("fight over", () => !CombatManager.Instance.IsInProgress);
        await Seconds(5);
        Log($"after the fight: ghost HP {ghost.Creature.CurrentHp}, ghosts left {GhostState.Ghosts.Count()}");
        Screenshot("after");
    }

    private static bool PlayPhase() =>
        CombatManager.Instance.IsInProgress &&
        RunManager.Instance.ActionQueueSynchronizer.CombatState == ActionSynchronizerCombatState.PlayPhase;

    // Same as typing it into the developer console: it runs in both games.
    private static void Command(MegaCrit.Sts2.Core.Entities.Players.Player me, string command) =>
        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
            new ConsoleCmdGameAction(me, command, CombatManager.Instance.IsInProgress));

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
