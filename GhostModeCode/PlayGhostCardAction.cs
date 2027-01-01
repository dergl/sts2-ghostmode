using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using GhostMode.GhostModeCode.Cards;

namespace GhostMode.GhostModeCode;

// A ghost uses one of its cards on an ally or an enemy.
public class PlayGhostCardAction(Player ghost, string cardEntry, uint targetId) : GameAction
{
    public override ulong OwnerId => ghost.NetId;

    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    protected override async Task ExecuteAction()
    {
        // Checked again here: the target may have died, or the ghost may have ended their turn.
        var target = ghost.Creature.CombatState?.GetCreature(targetId);
        var held = GhostState.HandOf(ghost).FirstOrDefault(c => c.Id.Entry == cardEntry);
        var usable = held != null && IsTarget(held, target) && GhostState.CanUseCards(ghost);
        var problem = usable ? held!.Problem(target!) : null;
        var card = usable && problem == null ? GhostState.Take(ghost, cardEntry) : null;
        // Nothing happens. (Not Cancel(), which the game reports as an error once an action runs.)
        if (card == null)
        {
            // Back into the hand of whoever tried.
            if (held != null && LocalContext.IsMe(ghost))
            {
                NCombatRoom.Instance?.Ui.Hand.TryCancelCardPlay(held);
                if (problem != null) GhostNotice.Show(problem, Name(target!.Player!));
            }
            return;
        }

        GhostHand.Remove(card);

        MainFile.Logger.Info($"{ghost.NetId} uses {cardEntry} on {targetId}, risk {GhostState.RiskOf(ghost)}%");
        await card.Resolve(new GameActionPlayerChoiceContext(this), target!);
    }

    private static string Name(Player player) =>
        PlatformUtil.GetPlayerNameRaw(RunManager.Instance.NetService.Platform, player.NetId);

    private static bool IsTarget(GhostCard card, Creature? creature) =>
        creature is { IsDead: false } &&
        (card.TargetType == TargetType.AnyEnemy ? creature.IsEnemy : creature.IsPlayer);

    public override INetAction ToNetAction() => new NetPlayGhostCardAction
    {
        cardEntry = cardEntry,
        targetId = targetId
    };

    public override string ToString() => $"PlayGhostCardAction {ghost.NetId} -> {targetId}: {cardEntry}";
}

public struct NetPlayGhostCardAction : INetAction
{
    public string cardEntry;
    public uint targetId;

    public GameAction ToGameAction(Player player) => new PlayGhostCardAction(player, cardEntry, targetId);

    public void Serialize(PacketWriter writer)
    {
        writer.WriteString(cardEntry);
        writer.WriteUInt(targetId);
    }

    public void Deserialize(PacketReader reader)
    {
        cardEntry = reader.ReadString();
        targetId = reader.ReadUInt();
    }
}
