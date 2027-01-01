using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GhostMode.GhostModeCode.Cards;

public sealed class LendSpirit : GhostCard
{
    public override int FirstAct => 2;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target) =>
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, target.Player!);
}
