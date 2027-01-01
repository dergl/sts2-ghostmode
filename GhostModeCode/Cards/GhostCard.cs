using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace GhostMode.GhostModeCode.Cards;

// A card only a ghost holds. It is never drawn, never in a pile, and not played through the game's
// card play, so nothing that counts or reacts to played cards sees it.
public abstract class GhostCard : CardModel
{
    // Status, not Skill, so enemies that punish Skills or Attacks leave ghosts alone. No energy cost.
    protected GhostCard(TargetType target = TargetType.AnyAlly)
        : base(-1, CardType.Status, CardRarity.Status, target, shouldShowInCardLibrary: false)
    {
    }

    // Not part of any card pool, so it never shows up as a reward.
    public override CardPoolModel Pool => ModelDb.CardPool<TokenCardPool>();

    public override int MaxUpgradeLevel => 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    private string Art => $"res://GhostMode/images/card_portraits/{Id.Entry.ToLowerInvariant()}.png";

    public override string PortraitPath => Art;

    public override string BetaPortraitPath => Art;

    protected override string PortraitPngPath => Art;

    // The first act (0 to 2) this card can be dealt in.
    public virtual int FirstAct => 0;

    // Numbers grow with the act.
    public virtual void SetAct(int act)
    {
    }

    // What the card does, run in every player's game. Anything it applies has no source: the ghost's
    // relics and powers stay out of it.
    public abstract Task Resolve(PlayerChoiceContext choiceContext, Creature target);

    protected static int ForAct(int act, int first, int second, int third) =>
        act <= 0 ? first : act == 1 ? second : third;
}
