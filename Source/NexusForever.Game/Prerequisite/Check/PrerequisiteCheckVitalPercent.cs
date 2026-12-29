using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.VitalPercent)]
    public class PrerequisiteCheckVitalPercent : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckVitalPercent> log;

        public PrerequisiteCheckVitalPercent(
            ILogger<PrerequisiteCheckVitalPercent> log)
        {
            this.log = log;
        }

        #endregion

        /// <summary>
        /// Compares the <see cref="Vital"/> objectId of the <see cref="IPlayer"/> in percent of its maximum with value.
        /// </summary>
        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            return VitalPercentage.Meets(log, player, comparison, value, (Vital)objectId, PrerequisiteType.VitalPercent);
        }
    }
}
