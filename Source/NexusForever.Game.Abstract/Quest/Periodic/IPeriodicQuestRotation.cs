using NexusForever.Game.Static.Quest;

namespace NexusForever.Game.Abstract.Quest.Periodic
{
    public interface IPeriodicQuestRotation
    {
        /// <summary>
        /// Current rotation seed.
        /// </summary>
        /// <remarks>
        /// This is sent to the client and is used to determine what quests are available for this rotation.
        /// </remarks>
        ulong Seed { get; }

        /// <summary>
        /// Initialise the periodic quest rotation.
        /// </summary>
        /// <param name="date">The current date the start the rotation from.</param>
        void Initialise(DateOnly date);

        /// <summary>
        /// Create and store a new <see cref="IPeriodicQuestRotationGroup"/> with the supplied group id and collection of quests offered for the current rotation.
        /// </summary>
        void AddGroup(uint id, IEnumerable<uint> offers);

        /// <summary>
        /// Get the <see cref="IPeriodicQuestRotationGroup"/> with the supplied group id for the current rotation.
        /// </summary>
        IPeriodicQuestRotationGroup GetGroup(uint id);

        /// <summary>
        /// Get next reset <seealso cref="DateTime"/> for the specific <see cref="QuestRepeatPeriod"/>.
        /// </summary>
        DateTime? GetNextReset(QuestRepeatPeriod period);
    }
}
