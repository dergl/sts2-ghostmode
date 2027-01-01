#if GHOSTTEST
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;

namespace GhostMode.GhostModeCode.Testing;

// Lets the self-test set things up the same way in every game.
//   ghostdebug cards <ID,ID>|random   what ghosts are dealt
//   ghostdebug maxhp <n>          your max HP
public class GhostDebugConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => "ghostdebug";
    public override string Args => "cards <ID,ID>|random / maxhp <n>";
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
            default:
                return new CmdResult(success: false, Args);
        }
    }
}
#endif
