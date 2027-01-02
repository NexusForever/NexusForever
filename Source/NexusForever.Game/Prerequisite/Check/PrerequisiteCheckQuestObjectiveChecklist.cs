using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.QuestObjective6)]
    public class PrerequisiteCheckQuestObjectiveChecklist : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckQuestObjectiveChecklist> log;

        public PrerequisiteCheckQuestObjectiveChecklist(
            ILogger<PrerequisiteCheckQuestObjectiveChecklist> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            // without a creature as the target nothing can be finished
            bool isChecked = parameters.Target is not (null or IPlayer)
                && player.QuestManager.IsObjectiveChecked((ushort)objectId, value, parameters.Target.QuestChecklistIdx);

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isChecked;
                case PrerequisiteComparison.NotEqual:
                    return !isChecked;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.QuestObjective6}!");
                    return false;
            }
        }
    }
}
