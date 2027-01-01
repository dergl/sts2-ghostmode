using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace GhostMode.GhostModeCode;

// A ghost uses one of its cards on an ally.
public class PlayGhostCardAction(Player ghost, string cardEntry, ulong targetId) : GameAction
{
    public override ulong OwnerId => ghost.NetId;

    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    protected override async Task ExecuteAction()
    {
        var target = ghost.RunState.GetPlayer(targetId);

        // Checked again here: the ally may have gone down, or the ghost may have ended their turn.
        var card = target is { Creature.IsDead: false } && GhostState.CanUseCards(ghost)
            ? GhostState.Take(ghost, cardEntry)
            : null;
        if (card == null)
        {
            Cancel();
            return;
        }

        MainFile.Logger.Info($"{ghost.NetId} uses {cardEntry} on {targetId}");
        await card.Resolve(target!.Creature);
    }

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
    public ulong targetId;

    public GameAction ToGameAction(Player player) => new PlayGhostCardAction(player, cardEntry, targetId);

    public void Serialize(PacketWriter writer)
    {
        writer.WriteString(cardEntry);
        writer.WriteULong(targetId);
    }

    public void Deserialize(PacketReader reader)
    {
        cardEntry = reader.ReadString();
        targetId = reader.ReadULong();
    }
}
