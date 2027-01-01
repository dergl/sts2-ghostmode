using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace GhostMode.GhostModeCode;

// What ghost cards cost: after the fight, the risk they added up decides whether the revived player
// loses a random relic.
public static class GhostPrice
{
    // Costs this much max HP instead when there is no relic to take.
    private const int MaxHpPrice = 5;

    // Starter and Ancient relics are safe. Used up ones are fair game.
    public static IEnumerable<RelicModel> AtStake(Player player) =>
        player.Relics.Where(r => r.Rarity is not (RelicRarity.Starter or RelicRarity.Ancient));

    public static async Task Collect(IRunState run)
    {
        // The players' order, which is the same in every game.
        foreach (var player in run.Players)
        {
            var risk = GhostState.RiskOf(player);
            if (risk <= 0) continue;

            // From the run's seed: every game rolls the same, and quitting doesn't allow another try.
            var rng = new Rng(run.Rng.Seed, $"ghost_price_{player.NetId}_{run.TotalFloor}");
            var hits = risk / 100 + (rng.NextInt(100) < risk % 100 ? 1 : 0);
            var name = PlatformUtil.GetPlayerNameRaw(RunManager.Instance.NetService.Platform, player.NetId);
            MainFile.Logger.Info($"{player.NetId} pays for {risk}% risk: {hits} hit(s)");

            if (hits == 0) GhostNotice.Show("GHOSTMODE_SAFE", name);

            for (var i = 0; i < hits; i++) await TakeSomething(player, rng, name);
        }
    }

    private static async Task TakeSomething(Player player, Rng rng, string name)
    {
        var relic = rng.NextItem(AtStake(player));
        if (relic != null)
        {
            MainFile.Logger.Info($"{player.NetId} loses {relic.Id.Entry}");
            GhostNotice.Show("GHOSTMODE_LOST_RELIC", name, ("Relic", relic.Title.GetFormattedText()));
            await RelicCmd.Remove(relic);
            return;
        }

        // Never below 1 max HP. Set directly: this is not damage, so nothing should react to it.
        var lost = Math.Min(MaxHpPrice, player.Creature.MaxHp - 1);
        if (lost <= 0) return;

        MainFile.Logger.Info($"{player.NetId} loses {lost} max HP");
        GhostNotice.Show("GHOSTMODE_LOST_HP", name, ("Amount", lost.ToString()));
        await CreatureCmd.SetMaxHp(player.Creature, player.Creature.MaxHp - lost);
    }
}

// After everything that happens on victory, and before the game saves.
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
public static class PricePatch
{
    private static void Postfix(IRunState runState, ref Task __result) => __result = Then(__result, runState);

    private static async Task Then(Task victory, IRunState run)
    {
        await victory;
        await GhostPrice.Collect(run);
    }
}
