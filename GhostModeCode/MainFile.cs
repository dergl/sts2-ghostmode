using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Modding;

namespace GhostMode.GhostModeCode;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "GhostMode";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        Harmony harmony = new(ModId);
        harmony.PatchAll(Assembly.GetExecutingAssembly());

        // A ghost only lasts until its fight is over. Set up too, for fights left through the menu.
        CombatManager.Instance.CombatSetUp += _ => GhostState.Clear();
        CombatManager.Instance.CombatEnded += _ => GhostState.Clear();
        CombatManager.Instance.CombatWon += _ => GhostState.Clear();
        GhostState.Changed += GhostHandView.Refresh;

        // The cards are greyed out while they can't be used.
        CombatManager.Instance.TurnStarted += _ => GhostHandView.UpdateUsable();
        CombatManager.Instance.PlayerEndedTurn += (_, _) => GhostHandView.UpdateUsable();
        CombatManager.Instance.PlayerUnendedTurn += _ => GhostHandView.UpdateUsable();
        CombatManager.Instance.AboutToSwitchToEnemyTurn += _ => GhostHandView.UpdateUsable();

#if GHOSTTEST
        Testing.SelfTest.Start();
#endif
    }
}
