using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Instance;

namespace NexusForever.WorldServer.Network.Message.Handler.Instance
{
    public class ClientClosedInstanceSettingsHandler : IMessageHandler<IWorldSession, ClientClosedInstanceSettings>
    {
        public void HandleMessage(IWorldSession session, ClientClosedInstanceSettings closedInstanceSettings)
        {
            // the client clears the portal guid after submitting instance settings, the subsequent close notification contains no guid
            if (closedInstanceSettings.InstancePortalUnitId == 0)
                return;

            session.Player.InstancePortalManager.RemoveActiveEntrance(closedInstanceSettings.InstancePortalUnitId);
        }
    }
}
