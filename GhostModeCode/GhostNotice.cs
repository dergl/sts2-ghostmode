using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;

namespace GhostMode.GhostModeCode;

// A few lines near the top of the screen saying what going down has cost, above the rewards screen.
public static class GhostNotice
{
    private const string NodeName = "GhostNotices";
    private const double Seconds = 6;

    public static void Show(string key, string player, params (string Name, string Value)[] values)
    {
        var run = NRun.Instance;
        if (run == null) return;

        var text = new LocString("gameplay_ui", key);
        text.Add("Player", player);
        foreach (var (name, value) in values) text.Add(name, value);

        var list = run.GetNodeOrNull<VBoxContainer>($"{NodeName}/List");
        if (list == null)
        {
            var layer = new CanvasLayer { Name = NodeName, Layer = 100 };
            run.AddChild(layer);
            list = new VBoxContainer { Name = "List", MouseFilter = Control.MouseFilterEnum.Ignore };
            layer.AddChild(list);
            list.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
            list.OffsetTop = 150;
        }

        var label = new Label
        {
            Text = text.GetFormattedText(),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", 34);
        label.AddThemeColorOverride("font_color", new Color(0.65f, 1, 0.92f));
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 10);
        list.AddChild(label);

        var timer = new Godot.Timer { WaitTime = Seconds, OneShot = true, Autostart = true };
        timer.Timeout += label.QueueFree;
        label.AddChild(timer);
    }
}
