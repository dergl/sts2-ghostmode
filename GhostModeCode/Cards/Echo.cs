using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;

namespace GhostMode.GhostModeCode.Cards;

// The game's own power for this, which lasts until the end of the turn.
public sealed class Echo : GhostCard
{
    public override int FirstAct => 2;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DuplicationPower>()];

    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target) =>
        await PowerCmd.Apply<DuplicationPower>(choiceContext, target, 1, null, null);
}
