using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.Health)]
    public class PrerequisiteCheckHealth : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckHealth> log;

        public PrerequisiteCheckHealth(
            ILogger<PrerequisiteCheckHealth> log)
        {
            this.log = log;
        }

        #endregion

        /// <summary>
        /// Compares the health of the <see cref="IPlayer"/> in percent of the maximum health with value.
        /// </summary>
        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            return VitalPercentage.Meets(log, player, comparison, value, Vital.Health, PrerequisiteType.Health);
        }
    }
}
