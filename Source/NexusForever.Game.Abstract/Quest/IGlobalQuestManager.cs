using NexusForever.Game.Static.Quest;

namespace NexusForever.Game.Abstract.Quest
{
    public interface IGlobalQuestManager
    {
        void Initialise();

        /// <summary>
        /// Return <see cref="IQuestInfo"/> for supplied quest.
        /// </summary>
        IQuestInfo GetQuestInfo(ushort questId);

        /// <summary>
        /// Return a collection of creatures that start the supplied quest.
        /// </summary>
        IEnumerable<uint> GetQuestGivers(ushort questId);

        /// <summary>
        /// Return a collection of creatures that finish the supplied quest.
        /// </summary>
        IEnumerable<uint> GetQuestReceivers(ushort questId);

        /// <summary>
        /// Return <see cref="ICommunicatorMessage"/> for supplied id.
        /// </summary>
        ICommunicatorMessage GetCommunicatorMessage(uint id);

        /// <summary>
        /// Return <see cref="ICommunicatorMessage"/> for supplied id.
        /// </summary>
        ICommunicatorMessage GetCommunicatorMessage<T>(T id) where T : Enum;

        /// <summary>
        /// Return a collection of <see cref="ICommunicatorMessage"/>'s that start the supplied quest.
        /// </summary>
        IEnumerable<ICommunicatorMessage> GetQuestCommunicatorMessages(ushort questId);

        /// <summary>
        /// Return a collection of <see cref="ICommunicatorMessage"/>'s that are triggered when a quest hits a certain state.
        /// </summary>
        IEnumerable<ICommunicatorMessage> GetQuestCommunicatorQuestStateTriggers(ushort questId, QuestState state);
    }
}