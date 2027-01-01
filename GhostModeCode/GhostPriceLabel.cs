using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace GhostMode.GhostModeCode;

// Above your hand while you are a ghost: what it has cost so far and what the next card adds. In the
// run's last fight, the limit of one card per turn instead.
public static class GhostPriceLabel
{
    private const string NodeName = "GhostPrice";
    private const float Height = 390; // above the bottom of the screen

    public static void Refresh()
    {
        var ui = NCombatRoom.Instance?.Ui;
        if (ui == null) return;

        var me = GhostState.Ghosts.FirstOrDefault(p => LocalContext.IsMe(p));
        var label = ui.GetNodeOrNull<Label>(NodeName);
        if (me == null)
        {
            if (label == null) return;
            ui.RemoveChild(label);
            label.QueueFreeSafely();
            return;
        }

        label ??= Create(ui);
        label.Text = Text(me);
    }

    // Without a relic to lose it's about max HP.
    private static string Text(Player me)
    {
        if (GhostState.IsLastFight(me))
        {
            if (GhostState.HandOf(me).Count == 0) return "";
            var limit = GhostState.HasUsedCardThisTurn(me) ? "GHOSTMODE_LAST_FIGHT_USED" : "GHOSTMODE_LAST_FIGHT";
            return new LocString("gameplay_ui", limit).GetFormattedText();
        }

        var key = GhostPrice.AtStake(me).Any() ? "GHOSTMODE_RISK_RELIC"
            : me.Creature.MaxHp > 1 ? "GHOSTMODE_RISK_HP"
            : "GHOSTMODE_RISK_NONE";
        var text = new LocString("gameplay_ui", key);
        text.Add("Risk", GhostState.RiskOf(me).ToString());

        var line = text.GetFormattedText();
        if (GhostState.HandOf(me).Count == 0) return line;

        var next = new LocString("gameplay_ui", "GHOSTMODE_RISK_NEXT");
        next.Add("Next", GhostState.NextRiskOf(me).ToString());
        return $"{line}   {next.GetFormattedText()}";
    }

    private static Label Create(Control ui)
    {
        var label = new Label
        {
            Name = NodeName,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", 26);
        label.AddThemeColorOverride("font_color", new Color(0.65f, 1, 0.92f));
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 8);
        ui.AddChild(label);
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        label.OffsetTop = -Height;
        label.OffsetBottom = -Height + 36;
        return label;
    }
}
