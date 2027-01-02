using Microsoft.Extensions.Logging;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.QuestObjective3)]
    public class PrerequisiteCheckQuestObjective3 : PrerequisiteCheckQuestObjectiveProgress
    {
        protected override PrerequisiteType Type => PrerequisiteType.QuestObjective3;
        protected override uint Index => 3u;

        public PrerequisiteCheckQuestObjective3(
            ILogger<PrerequisiteCheckQuestObjective3> log)
            : base(log)
        {
        }
    }
}
