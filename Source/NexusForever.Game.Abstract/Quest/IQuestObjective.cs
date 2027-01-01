using NexusForever.Database.Character;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Quest
{
    public interface IQuestObjective : IUpdate, IDatabaseCharacter
    {
        IQuestInfo QuestInfo { get; }
        IQuestObjectiveInfo ObjectiveInfo { get; }
        byte Index { get; }
        uint Progress { get; set; }
        uint? Timer { get; set; }

        /// <summary>
        /// Returns if the time limit of the <see cref="IQuestObjective"/> has run out.
        /// </summary>
        bool HasTimerElapsed { get; }

        /// <summary>
        /// Return if the objective has been completed.
        /// </summary>
        bool IsComplete();

        /// <summary>
        /// Update object progress with supplied update.
        /// </summary>
        void ObjectiveUpdate(uint update);

        /// <summary>
        /// Complete this <see cref="IQuestObjective"/>.
        /// </summary>
        void Complete();

        /// <summary>
        /// Remove any progress and time from the <see cref="IQuestObjective"/>.
        /// </summary>
        void Reset();
    }
}