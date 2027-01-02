using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IQuestManager : IDisposable, IDatabaseCharacter, IUpdate
    {
        void SendInitialPackets();

        /// <summary>
        /// Initialise a new <see cref="IQuestManager"/> from existing <see cref="CharacterModel"/> database model.
        /// </summary>
        void Initialise(IPlayer owner, CharacterModel model);

        /// <summary>
        /// Get an active <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        IQuest GetActiveQuest<T>(T questId) where T : Enum;

        /// <summary>
        /// Get an active <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        IQuest GetActiveQuest(ushort questId);

        /// <summary>
        /// Returns a collection of all active quests.
        /// </summary>
        IEnumerable<IQuest> GetActiveQuests();

        /// <summary>
        /// Return <see cref="QuestState"/> for supplied quest.
        /// </summary>
        QuestState? GetQuestState<T>(T questId) where T : Enum;

        /// <summary>
        /// Return <see cref="QuestState"/> for supplied quest.
        /// </summary>
        QuestState? GetQuestState(ushort questId);

        /// <summary>
        /// Returns if the objective at the supplied index of an active quest is open but not complete.
        /// </summary>
        bool IsObjectiveOpen(ushort questId, uint index);

        /// <summary>
        /// Returns if the objective at the supplied index is complete, this includes any objective of a completed quest.
        /// </summary>
        bool IsObjectiveComplete(ushort questId, uint index);

        /// <summary>
        /// Return the progress of the objective at the supplied index as it is shown to the player.
        /// </summary>
        /// <remarks>
        /// This is the needed amount for any objective of a completed quest and 0 for a quest which isn't active.
        /// </remarks>
        uint GetObjectiveProgress(ushort questId, uint index);

        /// <summary>
        /// Returns if the bit at the supplied checklist index is set for the checklist objective at the supplied index of an active quest.
        /// </summary>
        bool IsObjectiveChecked(ushort questId, uint index, byte checklistIndex);

        /// <summary>
        /// Mention a quest from supplied quest id, skipping any prerequisites checks.
        /// </summary>
        void QuestMention(ushort questId);

        /// <summary>
        /// Mention a quest from supplied <see cref="IQuestInfo"/>, skipping any prerequisites checks.
        /// </summary>
        void QuestMention(IQuestInfo info);

        /// <summary>
        /// Add a quest from supplied id, optionally supplying <see cref="IItem"/> which was used to start the quest.
        /// </summary>
        void QuestAdd(ushort questId, IItem item);

        /// <summary>
        /// Add a quest from supplied quest id.
        /// </summary>
        void QuestAdd<T>(T questId) where T : Enum;

        /// <summary>
        /// Add a quest from supplied quest id.
        /// </summary>
        void QuestAdd(ushort questId);

        /// <summary>
        /// Add a quest from supplied <see cref="IQuestInfo"/>, skipping any prerequisites checks.
        /// </summary>
        void QuestAdd(IQuestInfo info);

        /// <summary>
        /// Retry an inactive quest id that was previously failed.
        /// </summary>
        void QuestRetry(ushort questId);

        /// <summary>
        /// Abandon an active quest.
        /// </summary>
        void QuestAbandon(ushort questId);

        /// <summary>
        /// Complete all <see cref="IQuestObjective"/>'s for supplied active quest id.
        /// </summary>
        void QuestAchieve(ushort questId);

        /// <summary>
        /// Complete single <see cref="IQuestObjective"/> for supplied active quest id.
        /// </summary>
        void QuestAchieveObjective(ushort questId, byte index);

        /// <summary>
        /// Complete an achieved quest supplying an optional reward and whether the quest was completed from the communicator.
        /// </summary>
        void QuestComplete(ushort questId, ushort reward, bool communicator);

        /// <summary>
        /// Complete an achieved <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        void QuestComplete<T>(T questId) where T : Enum;

        /// <summary>
        /// Complete an achieved <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        void QuestComplete(ushort questId);

        /// <summary>
        /// Ignore or acknowledge an inactive quest.
        /// </summary>
        void QuestIgnore(ushort questId, bool ignored);

        /// <summary>
        /// Track or hide an active quest.
        /// </summary>
        void QuestTrack(ushort questId, bool tracked);

        /// <summary>
        /// Share supplied quest with another <see cref="IPlayer"/>.
        /// </summary>
        void QuestShare(ushort questId);

        /// <summary>
        /// Accept or deny a shared quest from another <see cref="IPlayer"/>.
        /// </summary>
        void QuestShareResult(ushort questId, bool result);

        /// <summary>
        /// Update any active quest <see cref="IQuestObjective"/>'s with supplied <see cref="QuestObjectiveType"/> and data with progress.
        /// </summary>
        /// <remarks>
        /// Weight scales the progress of kill objectives that are measured in percent, all others ignore it.
        /// Checklist objectives take the bits to set as progress.
        /// </remarks>
        void ObjectiveUpdate(QuestObjectiveType type, uint data, uint progress, float weight = 1f);

        // <summary>
        /// Update any active quest <see cref="IQuestObjective"/>'s with supplied ID with progress.
        /// </summary>
        void ObjectiveUpdate(uint id, uint progress);
    }
}