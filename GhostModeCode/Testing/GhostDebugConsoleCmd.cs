#if GHOSTTEST
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Runs;

namespace GhostMode.GhostModeCode.Testing;

// Lets the self-test set things up the same way in every game.
//   ghostdebug cards <ID,ID>|random   what ghosts are dealt
//   ghostdebug maxhp <n>          your max HP
//   ghostdebug twobosses          the last act gets two bosses (before "act 3")
//   ghostdebug boss first|second  enters that boss on the map, as a real boss fight
public class GhostDebugConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => "ghostdebug";
    public override string Args => "cards <ID,ID>|random / maxhp <n> / twobosses / boss first|second";
    public override string Description => "Ghost Mode self-test setup.";
    public override bool IsNetworked => true;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        switch (args)
        {
            case ["cards", var which]:
                GhostState.DealOnly = which.Equals("random", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : which.Split(',').ToHashSet(StringComparer.OrdinalIgnoreCase);
                return new CmdResult(success: true, $"Dealing: {which}");
            case ["maxhp", var amount] when issuingPlayer != null && int.TryParse(amount, out var hp):
                return new CmdResult(CreatureCmd.SetMaxAndCurrentHp(issuingPlayer.Creature, hp),
                    success: true, $"Max HP {hp}");
            case ["twobosses"] when issuingPlayer != null:
                var act = (ActModel)issuingPlayer.RunState.Acts[^1];
                act.SetBossEncounter(ModelDb.Encounter<QueenBoss>());
                act.SetSecondBossEncounter(ModelDb.Encounter<AeonglassBoss>());
                return new CmdResult(success: true, "Two bosses");
            case ["boss", var which] when issuingPlayer != null:
                var map = issuingPlayer.RunState.Map;
                var point = which == "second" ? map.SecondBossMapPoint! : map.BossMapPoint;
                return new CmdResult(RunManager.Instance.EnterMapCoord(point.coord), success: true, $"Boss: {which}");
            default:
                return new CmdResult(success: false, Args);
        }
    }
}
#endif
