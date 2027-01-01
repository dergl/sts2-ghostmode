using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace GhostMode.GhostModeCode.Cards;

public sealed class PaleVeil : GhostCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 6)];

    public override void SetAct(int act) => DynamicVars["Amount"].BaseValue = ForAct(act, 6, 10, 15);

    // Unpowered: neither the ghost's nor the ally's Dexterity or Frail change the number on the card.
    public override async Task Resolve(PlayerChoiceContext choiceContext, Creature target) =>
        await CreatureCmd.GainBlock(target, DynamicVars["Amount"].BaseValue, ValueProp.Unpowered, null);
}
