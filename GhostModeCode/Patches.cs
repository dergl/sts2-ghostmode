using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using GhostMode.GhostModeCode.Cards;

namespace GhostMode.GhostModeCode;

// Runs in every player's game when someone goes down while the fight goes on.
[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.HandlePlayerDeath))]
public static class DeathPatch
{
    private static void Postfix(Player player)
    {
        if (!CombatManager.Instance.IsInProgress) return;
        if (player.RunState.Players.All(p => p.Creature.IsDead)) return; // the run is lost

        GhostState.Deal(player);
    }
}

// The game ends the turn of everyone who is down by itself. Not for a ghost who still has cards to use:
// the team waits until they press End Turn. (Going down during your own turn still ends that one.)
[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.SetReadyToEndTurn))]
public static class GhostTurnPatch
{
    // canBackOut is false when the game ends a turn, true when the player pressed the button.
    private static bool Prefix(Player player, bool canBackOut) => canBackOut || !GhostState.TakesPart(player);
}

[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.CanUnEndTurn))]
public static class GhostUndoEndTurnPatch
{
    private static void Postfix(Player player, ref bool __result)
    {
        if (GhostState.TakesPart(player)) __result = true;
    }
}

[HarmonyPatch(typeof(NEndTurnButton), nameof(NEndTurnButton.PlayerCanTakeAction))]
public static class GhostEndTurnButtonPatch
{
    private static void Postfix(Player player, ref bool __result)
    {
        if (GhostState.TakesPart(player)) __result = true;
    }
}

// Keeps the button from glowing as if there was nothing left to do while the ghost holds cards.
[HarmonyPatch(typeof(NEndTurnButton), nameof(NEndTurnButton.HasPlayableCard))]
public static class GhostButtonGlowPatch
{
    private static void Postfix(ref bool __result)
    {
        if (GhostState.Ghosts.Any(p => LocalContext.IsMe(p) && GhostState.CanUseCards(p))) __result = true;
    }
}

// Ghost cards are shown as type "Ghost".
[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateTypePlaque))]
public static class CardTypeLabelPatch
{
    private static void Postfix(NCard __instance)
    {
        if (__instance.Model is not GhostCard) return;

        __instance._typeLabel.SetTextAutoSize(
            new LocString("gameplay_ui", "GHOSTMODE_CARD_TYPE").GetFormattedText());
    }
}

// A teal frame: the game's colorless one with another hue.
[HarmonyPatch(typeof(CardModel), nameof(CardModel.FrameMaterial), MethodType.Getter)]
public static class CardFramePatch
{
    private static ShaderMaterial? _frame;

    private static void Postfix(CardModel __instance, ref Material __result)
    {
        if (__instance is not GhostCard) return;

        if (_frame == null)
        {
            _frame = (ShaderMaterial)__result.Duplicate();
            _frame.SetShaderParameter("h", 0.48f);
            _frame.SetShaderParameter("s", 0.7f);
            _frame.SetShaderParameter("v", 1.1f);
        }

        __result = _frame;
    }
}
