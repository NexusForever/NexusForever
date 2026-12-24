using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.InSubZone)]
    public class PrerequisiteCheckInSubZone : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckInSubZone> log;

        public PrerequisiteCheckInSubZone(
            ILogger<PrerequisiteCheckInSubZone> log)
        {
            this.log = log;
        }

        #endregion

        /// <summary>
        /// Checks if the <see cref="IPlayer"/> is in the world zone value or in any zone below it, objectId is not used.
        /// </summary>
        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return player.IsInZone(value);
                case PrerequisiteComparison.NotEqual:
                    return !player.IsInZone(value);
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.InSubZone}!");
                    return false;
            }
        }
    }
}
