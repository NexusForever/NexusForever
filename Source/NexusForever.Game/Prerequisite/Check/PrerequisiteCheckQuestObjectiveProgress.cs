using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Compares the progress of a quest objective, there is a <see cref="PrerequisiteType"/> for each objective index.
    /// </summary>
    public abstract class PrerequisiteCheckQuestObjectiveProgress : IPrerequisiteCheck
    {
        protected abstract PrerequisiteType Type { get; }
        protected abstract uint Index { get; }

        private readonly ILogger log;

        protected PrerequisiteCheckQuestObjectiveProgress(
            ILogger log)
        {
            this.log = log;
        }

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            uint progress = player.QuestManager.GetObjectiveProgress((ushort)objectId, Index);
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return progress == value;
                case PrerequisiteComparison.NotEqual:
                    return progress != value;
                case PrerequisiteComparison.GreaterThan:
                    return progress > value;
                case PrerequisiteComparison.GreaterThanOrEqual:
                    return progress >= value;
                case PrerequisiteComparison.LessThan:
                    return progress < value;
                case PrerequisiteComparison.LessThanOrEqual:
                    return progress <= value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {Type}!");
                    return false;
            }
        }
    }
}
