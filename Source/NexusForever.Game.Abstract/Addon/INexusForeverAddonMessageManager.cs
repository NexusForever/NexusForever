using NexusForever.Network.Session;

namespace NexusForever.Game.Abstract.Addon
{
    public interface INexusForeverAddonMessageManager
    {
        void SendMessage(IGameSession session, string message);
    }
}
