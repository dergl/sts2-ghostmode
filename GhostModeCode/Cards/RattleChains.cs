using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GhostMode.GhostModeCode.Cards;

public sealed class RattleChains() : GhostCard(TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 4)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    public override void SetAct(int act) => DynamicVars["Amount"].BaseValue = ForAct(act, 4, 7, 10);

    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target) =>
        await PowerCmd.Apply<RattleChainsPower>(choiceContext, target, DynamicVars["Amount"].BaseValue, null, null);
}

// Strength loss until the enemy's turn is over. Like Dark Shackles, under this card's name.
public sealed class RattleChainsPower : TemporaryStrengthPower
{
    public override AbstractModel OriginModel => ModelDb.Card<RattleChains>();

    protected override bool IsPositive => false;
}

// The power has no icon of its own, it borrows the one of Dark Shackles.
[HarmonyPatch(typeof(PowerModel))]
public static class RattleChainsIconPatch
{
    [HarmonyPatch(nameof(PowerModel.PackedIconPath), MethodType.Getter), HarmonyPostfix]
    private static void Icon(PowerModel __instance, ref string __result)
    {
        if (__instance is RattleChainsPower) __result = ModelDb.Power<DarkShacklesPower>().PackedIconPath;
    }

    [HarmonyPatch(nameof(PowerModel.ResolvedBigIconPath), MethodType.Getter), HarmonyPostfix]
    private static void BigIcon(PowerModel __instance, ref string __result)
    {
        if (__instance is RattleChainsPower) __result = ModelDb.Power<DarkShacklesPower>().ResolvedBigIconPath;
    }
}
