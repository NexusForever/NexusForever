using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Instance;

namespace NexusForever.WorldServer.Network.Message.Handler.Instance
{
    public class ClientClosedInstanceSettingsHandler : IMessageHandler<IWorldSession, ClientClosedInstanceSettings>
    {
        public void HandleMessage(IWorldSession session, ClientClosedInstanceSettings closedInstanceSettings)
        {
            session.EnqueueMessageEncrypted(new ServerHideInstanceGameModeDialog
            {
                InstancePortalUnitId = closedInstanceSettings.InstancePortalUnitId
            });
        }
    }
}
