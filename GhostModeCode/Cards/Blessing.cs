using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GhostMode.GhostModeCode.Cards;

public sealed class Blessing : GhostCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DexterityPower>()];

    public override void SetAct(int act) => DynamicVars["Amount"].BaseValue = ForAct(act, 1, 2, 2);

    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target)
    {
        var amount = DynamicVars["Amount"].BaseValue;
        await PowerCmd.Apply<StrengthPower>(choiceContext, target, amount, null, null);
        await PowerCmd.Apply<DexterityPower>(choiceContext, target, amount, null, null);
    }
}
