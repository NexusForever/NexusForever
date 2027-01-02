using NexusForever.Database;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Quest
{
    public interface IQuest : IDisposable, IUpdate, IDatabaseCharacter, IDatabaseState, IEnumerable<IQuestObjective>
    {
        ushort Id { get; }
        IQuestInfo Info { get; }
        QuestState State { get; set; }
        QuestStateFlags Flags { get; set; }
        uint? Timer { get; set; }
        DateTime? Reset { get; set; }

        /// <summary>
        /// Create a new <see cref="IQuest"/> from an existing database model.
        /// </summary>
        void Initialise(IPlayer owner, IQuestInfo info, CharacterQuestModel model);

        /// <summary>
        /// Create a new <see cref="IQuest"/> from supplied <see cref="IQuestInfo"/>.
        /// </summary>
        /// <remarks>
        /// The <see cref="IQuest"/> has no state until it is accepted, mentioned or ignored.
        /// </remarks>
        void Initialise(IPlayer owner, IQuestInfo info);

        /// <summary>
        /// Accept the <see cref="IQuest"/>, giving the <see cref="IPlayer"/> any pushed items and starting any timers.
        /// </summary>
        void Accept();

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be deleted.
        /// </summary>
        bool CanDelete();

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be abandoned.
        /// </summary>
        bool CanAbandon();

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be shared with another <see cref="IPlayer"/>.
        /// </summary>
        bool CanShare();

        /// <summary>
        /// Returns the owner <see cref="IPlayer"/> of the <see cref="IQuest"/>.
        /// </summary>
        IPlayer GetOwner();

        /// <summary>
        /// Return the <see cref="IQuestObjective"/> with the supplied id.
        /// </summary>
        IQuestObjective GetQuestObjective(uint id);

        /// <summary>
        /// Return <see cref="QuestStateFlags"/> including the complete flag of each finished <see cref="IQuestObjective"/>.
        /// </summary>
        QuestStateFlags GetStateFlags();

        /// <summary>
        /// Returns if the <see cref="IQuestObjective"/> with the supplied id can currently be progressed.
        /// </summary>
        bool IsObjectiveActive(uint id);

        /// <summary>
        /// Returns if the supplied <see cref="IQuestObjective"/> is open but not complete.
        /// </summary>
        /// <remarks>
        /// Optional objectives can stay open once the <see cref="IQuest"/> is achieved.
        /// </remarks>
        bool IsObjectiveOpen(IQuestObjective objective);

        /// <summary>
        /// Return the <see cref="IQuestObjective"/> with the supplied index.
        /// </summary>
        IQuestObjective GetQuestObjectiveByIndex(byte index);

        /// <summary>
        /// Complete the <see cref="IQuest"/> without rewards.
        /// </summary>
        void CompleteQuest();

        /// <summary>
        /// Complete the <see cref="IQuest"/> with the specified reward.
        /// </summary>
        void RewardQuest(ushort reward);

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s with supplied <see cref="QuestObjectiveType"/> and data with progress.
        /// </summary>
        /// <remarks>
        /// Weight scales the progress of kill objectives that are measured in percent, all others ignore it.
        /// Checklist objectives take the bits to set as progress.
        /// </remarks>
        void ObjectiveUpdate(QuestObjectiveType type, uint data, uint progress, float weight = 1f);

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s with supplied ID with progress.
        /// </summary>
        void ObjectiveUpdate(uint id, uint progress);

        /// <summary>
        /// Complete the <see cref="IQuestObjective"/> with supplied ID if it can currently be progressed.
        /// </summary>
        void ObjectiveComplete(uint id);
    }
}