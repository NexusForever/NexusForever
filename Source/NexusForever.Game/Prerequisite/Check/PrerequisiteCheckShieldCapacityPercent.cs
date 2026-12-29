using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.ShieldCapacityPercent)]
    public class PrerequisiteCheckShieldCapacityPercent : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckShieldCapacityPercent> log;

        public PrerequisiteCheckShieldCapacityPercent(
            ILogger<PrerequisiteCheckShieldCapacityPercent> log)
        {
            this.log = log;
        }

        #endregion

        /// <summary>
        /// Compares the shield of the <see cref="IPlayer"/> in percent of the maximum shield with value, objectId is not used.
        /// A value of 0 with <see cref="PrerequisiteComparison.GreaterThanOrEqual"/> asks if the <see cref="IPlayer"/> has a shield at all.
        /// </summary>
        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            return VitalPercentage.Meets(log, player, comparison, value, Vital.ShieldCapacity, PrerequisiteType.ShieldCapacityPercent);
        }
    }
}
