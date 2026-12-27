using System.Linq;
using NexusForever.Game.Abstract.Group;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.Map.Lock;
using NexusForever.Game.Static.Setting;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Instance;

namespace NexusForever.WorldServer.Network.Message.Handler.Instance
{
    public class ClientSetInstanceSettingsHandler : IMessageHandler<IWorldSession, ClientSetInstanceSettings>
    {
        private readonly IMapLockManager mapLockManager;
        private readonly IGroupManager groupManager;

        public ClientSetInstanceSettingsHandler(
            IMapLockManager mapLockManager,
            IGroupManager groupManager)
        {
            this.mapLockManager = mapLockManager;
            this.groupManager   = groupManager;
        }

        public void HandleMessage(IWorldSession session, ClientSetInstanceSettings setInstanceSettings)
        {
            IInstancePortalEntrance instancePortalEntrance = session.Player.InstancePortalManager.GetActiveEntrance(setInstanceSettings.InstancePortalUnitId);
            if (instancePortalEntrance == null)
                return;

            // client clears the portal locally right after submitting the request
            // even if the player fails validation we need to clear this first
            session.Player.InstancePortalManager.RemoveActiveEntrance(setInstanceSettings.InstancePortalUnitId);

            IContentMapLock mapLock;
            if (session.Player.GroupAssociation != 0)
                mapLock = mapLockManager.GetGroupLock(session.Player.GroupAssociation, instancePortalEntrance.WorldEntry.Id);
            else
                mapLock = mapLockManager.GetSoloLock(session.Player.Identity, instancePortalEntrance.WorldEntry.Id);

            WorldDifficulty difficulty = mapLock?.Difficulty
                ?? setInstanceSettings.Difficulty;

            // ensure selected difficulty is actually available
            if ((instancePortalEntrance.GetDifficulty(session.Player)
                & (WorldDifficultyFlags)(1 << (int)difficulty)) == 0)
                return;

            mapLock ??= CreateMapLock(session, setInstanceSettings, instancePortalEntrance);
            if (mapLock == null)
                return;

            session.Player.TeleportTo(instancePortalEntrance.WorldEntry, instancePortalEntrance.MapEntrance.Position, mapLock);
        }

        private IContentMapLock CreateMapLock(IWorldSession session, ClientSetInstanceSettings setInstanceSettings, IInstancePortalEntrance instancePortalEntrance)
        {
            IGroup group = null;
            if (session.Player.GroupAssociation != 0)
            {
                group = groupManager.GetGroup(session.Player.GroupAssociation);
                if (group == null)
                    return null;
            }

            byte lowestLevel = group?.Min(m => m.Level) ?? (byte)session.Player.Level;

            byte? scalingLevel = null;
            if (group != null && (setInstanceSettings.Parameters & InstanceParameterFlags.Scaling) != 0)
                scalingLevel = lowestLevel;

            byte? primeLevel = null;
            if (setInstanceSettings.Difficulty == WorldDifficulty.Veteran
                && (instancePortalEntrance.Parameters & InstanceParameterFlags.HasPrimeLevels) != 0)
            {
                if (!instancePortalEntrance.IsPrimeAllowed(lowestLevel))
                    return null;

                if (setInstanceSettings.PrimeLevel > instancePortalEntrance.GetMaxPrimeLevel(session.Player))
                    return null;

                primeLevel = setInstanceSettings.PrimeLevel;
            }

            if (group != null)
                return mapLockManager.CreateGroupLock(group, instancePortalEntrance.WorldEntry.Id, setInstanceSettings.Difficulty, primeLevel, scalingLevel);
            else
                return mapLockManager.CreateSoloLock(session.Player.Identity, instancePortalEntrance.WorldEntry.Id, setInstanceSettings.Difficulty, primeLevel, scalingLevel);
        }
    }
}
