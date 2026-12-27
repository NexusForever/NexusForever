using NexusForever.Game.Abstract.Addon;
using NexusForever.Game.Abstract.Chat;
using NexusForever.Game.Static.Chat;
using NexusForever.Network.Session;

namespace NexusForever.Game.Addon
{
    public class NexusForeverAddonMessageManager : INexusForeverAddonMessageManager
    {
        private readonly IGlobalChatManager globalChatManager;

        #region Dependency Injection

        public NexusForeverAddonMessageManager(
            IGlobalChatManager globalChatManager)
        {
            this.globalChatManager = globalChatManager;
        }

        #endregion

        public void SendMessage(IGameSession session, string message)
        {
            // TODO: really should be replaced with ICCom once implemented...
            globalChatManager.SendMessage(session, PackMessage(message), "NexusForever", ChatChannelType.Debug);
        }

        private string PackMessage(string message)
        {
            return $"NFDEBUG|{message}";
        }
    }
}
