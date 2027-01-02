using Microsoft.Extensions.Logging;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.QuestObjective2)]
    public class PrerequisiteCheckQuestObjective2 : PrerequisiteCheckQuestObjectiveProgress
    {
        protected override PrerequisiteType Type => PrerequisiteType.QuestObjective2;
        protected override uint Index => 2u;

        public PrerequisiteCheckQuestObjective2(
            ILogger<PrerequisiteCheckQuestObjective2> log)
            : base(log)
        {
        }
    }
}
