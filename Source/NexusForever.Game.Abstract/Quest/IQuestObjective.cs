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
        /// Return if the objective has been completed.
        /// </summary>
        bool IsComplete();

        /// <summary>
        /// Return if the target with the supplied checklist index has been finished.
        /// </summary>
        /// <remarks>
        /// This is never the case for objectives that aren't a checklist.
        /// </remarks>
        bool IsChecked(byte checklistIndex);

        /// <summary>
        /// Return the progress as it is shown to the player.
        /// </summary>
        /// <remarks>
        /// This is the amount of finished targets for checklist objectives and whole percent for kill objectives that are measured in percent.
        /// </remarks>
        uint GetDisplayProgress();

        /// <summary>
        /// Return the progress that is needed to complete the objective as it is shown to the player.
        /// </summary>
        uint GetDisplayMaxProgress();

        /// <summary>
        /// Update object progress with supplied update.
        /// </summary>
        /// <remarks>
        /// Weight scales the progress of kill objectives that are measured in percent, all others ignore it.
        /// Checklist objectives take the bits to set as progress.
        /// </remarks>
        void ObjectiveUpdate(uint update, float weight = 1f);

        /// <summary>
        /// Complete this <see cref="IQuestObjective"/>.
        /// </summary>
        void Complete();
    }
}