using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using GhostMode.GhostModeCode.Cards;

namespace GhostMode.GhostModeCode;

// Your own ghost cards, where the hand used to be. Click one, then click an ally.
public static class GhostHandView
{
    private const string NodeName = "GhostHand";
    private const float CardScale = 0.75f;
    private const float HoverScale = 0.95f;
    private const float Spacing = 250;

    public static void Refresh()
    {
        var ui = NCombatRoom.Instance?.Ui;
        if (ui == null) return;

        var old = ui.GetNodeOrNull<Control>(NodeName);
        if (old != null)
        {
            ui.RemoveChild(old);
            foreach (var card in old.GetChildren().OfType<NCard>().ToList()) card.QueueFreeSafely();
            old.QueueFreeSafely();
        }

        var me = GhostState.Ghosts.FirstOrDefault(p => LocalContext.IsMe(p));
        if (me == null) return;

        var hand = GhostState.HandOf(me);
        var root = new Control { Name = NodeName, MouseFilter = Control.MouseFilterEnum.Ignore };
        ui.AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        for (var i = 0; i < hand.Count; i++)
        {
            var center = new Vector2(ui.Size.X / 2 + (i - (hand.Count - 1) / 2f) * Spacing, ui.Size.Y - 170);
            AddCard(root, me, hand[i], center);
        }

        UpdateUsable();
    }

    public static void UpdateUsable()
    {
        var root = NCombatRoom.Instance?.Ui.GetNodeOrNull<Control>(NodeName);
        var me = GhostState.Ghosts.FirstOrDefault(p => LocalContext.IsMe(p));
        if (root == null || me == null) return;

        root.Modulate = GhostState.CanUseCards(me) ? Colors.White : new Color(0.5f, 0.5f, 0.5f);
    }

    private static void AddCard(Control root, Player me, GhostCard card, Vector2 center)
    {
        var node = NCard.Create(card);
        if (node == null) return;

        root.AddChild(node);
        node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
        node.Position = center;
        node.Scale = Vector2.One * CardScale;

        var size = NCard.defaultSize * CardScale;
        var click = new Control { Name = card.Id.Entry, Size = size, Position = center - size / 2 };
        root.AddChild(click);

        click.MouseEntered += () =>
        {
            node.Scale = Vector2.One * HoverScale;
            node.Position = center + Vector2.Up * 60;
        };
        click.MouseExited += () =>
        {
            node.Scale = Vector2.One * CardScale;
            node.Position = center;
        };
        click.GuiInput += input =>
        {
            // On release, so the same click doesn't also pick the target.
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
                TaskHelper.RunSafely(Aim(me, card, center + Vector2.Up * 180));
        };
    }

    // Shows the targeting arrow and sends the card to whoever gets picked.
    public static async Task Aim(Player me, GhostCard card, Vector2 from)
    {
        var targeting = NTargetManager.Instance;
        if (targeting.IsInSelection || !GhostState.CanUseCards(me)) return;

        targeting.StartTargeting(TargetType.AnyAlly, from, TargetMode.ClickMouseToTarget,
            () => !GhostState.CanUseCards(me) || !GhostState.HandOf(me).Contains(card), null);

        var target = await targeting.SelectionFinished() switch
        {
            NCreature creature => creature.Entity.Player,
            NMultiplayerPlayerState state => state.Player,
            _ => null
        };
        if (target == null || !GhostState.CanUseCards(me) || !GhostState.HandOf(me).Contains(card)) return;

        RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
            new PlayGhostCardAction(me, card.Id.Entry, target.NetId));
    }
}
