using Microsoft.Extensions.Logging;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.QuestObjective0)]
    public class PrerequisiteCheckQuestObjective0 : PrerequisiteCheckQuestObjectiveProgress
    {
        protected override PrerequisiteType Type => PrerequisiteType.QuestObjective0;
        protected override uint Index => 0u;

        public PrerequisiteCheckQuestObjective0(
            ILogger<PrerequisiteCheckQuestObjective0> log)
            : base(log)
        {
        }
    }
}
