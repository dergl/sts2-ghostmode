using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace GhostMode.GhostModeCode.Cards;

public sealed class Whisper : GhostCard
{
    public override int FirstAct => 1;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override void SetAct(int act) => DynamicVars.Cards.BaseValue = ForAct(act, 1, 1, 2);

    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target) =>
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, target.Player!);
}
