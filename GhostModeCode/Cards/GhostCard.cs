using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace GhostMode.GhostModeCode.Cards;

// A card a ghost can use once. It is never in a card pile and never goes through the game's card play,
// so no relic or power counts it. It is a Status only to have a type that nothing reacts to.
public abstract class GhostCard : CardModel
{
    protected GhostCard()
        : base(-1, CardType.Status, CardRarity.Status, TargetType.AnyAlly, shouldShowInCardLibrary: false)
    {
    }

    // Not part of any pool's card list, so it never shows up as a reward. The pool only provides the looks.
    public override CardPoolModel Pool => ModelDb.CardPool<TokenCardPool>();

    public override int MaxUpgradeLevel => 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    private string Art => $"res://GhostMode/images/card_portraits/{Id.Entry.ToLowerInvariant()}.png";

    public override string PortraitPath => Art;

    public override string BetaPortraitPath => Art;

    protected override string PortraitPngPath => Art;

    // Sets the card's numbers for the act (0 to 2).
    public abstract void SetAct(int act);

    // The effect. Runs in every player's game.
    public abstract Task Resolve(Creature target);

    protected static int ForAct(int act, int first, int second, int third) =>
        act <= 0 ? first : act == 1 ? second : third;
}
