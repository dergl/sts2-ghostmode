using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GhostMode.GhostModeCode.Cards;

public sealed class Looming() : GhostCard(TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    public override void SetAct(int act) => DynamicVars["Amount"].BaseValue = ForAct(act, 1, 2, 2);

    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target) =>
        await PowerCmd.Apply<VulnerablePower>(choiceContext, target, DynamicVars["Amount"].BaseValue, null, null);
}
