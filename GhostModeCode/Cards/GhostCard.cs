using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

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

    // Why the card can't do anything for this target, as a text key, or null. It isn't used up then.
    public virtual string? Problem(Creature target) => null;

    // What the card does, run in every player's game. Anything it applies has no source: the ghost's
    // relics and powers stay out of it.
    public abstract Task Resolve(PlayerChoiceContext choiceContext, Creature target);

    // The card choice on this PC's screen, while a ghost is picking.
    private static NSimpleCardSelectScreen? _picker;

    // Lets the ghost pick one of these cards. The team can go on playing in the meantime.
    protected async Task<CardModel?> Pick(PlayerChoiceContext choiceContext, IReadOnlyList<CardModel> cards,
        string prompt)
    {
        var prefs = new CardSelectorPrefs(new LocString("gameplay_ui", prompt), 1);
        var choice = CardSelectCmd.FromSimpleGrid(choiceContext, cards, Owner, prefs);
        // The screen is up by now.
        if (LocalContext.IsMe(Owner)) _picker = NOverlayStack.Instance?.Peek() as NSimpleCardSelectScreen;
        return (await choice).FirstOrDefault();
    }

    // When the team wins while the ghost is still picking, the game drops the action but leaves the
    // screen behind, under the rewards.
    public static void ClosePicker()
    {
        if (_picker != null && GodotObject.IsInstanceValid(_picker) && _picker.IsInsideTree())
            NOverlayStack.Instance?.Remove(_picker);
        _picker = null;
    }

    protected static int ForAct(int act, int first, int second, int third) =>
        act <= 0 ? first : act == 1 ? second : third;
}
