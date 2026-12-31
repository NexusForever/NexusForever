using System;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Compare the character's total ability tier points against the row's value.
    /// </summary>
    /// <remarks>
    /// The client's handler reads the total from the last ability point count it was sent and hands
    /// it to the unsigned comparator. The server compares its own total for the active action set,
    /// which is the one that count carries once it has gone out. objectId is not read. No shipped
    /// row uses this type.
    /// </remarks>
    [PrerequisiteCheck(PrerequisiteType.AbilityTierPoints)]
    public class PrerequisiteCheckAbilityTierPoints : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckAbilityTierPoints> log;

        public PrerequisiteCheckAbilityTierPoints(
            ILogger<PrerequisiteCheckAbilityTierPoints> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            uint state = (uint)Math.Max(0, player.SpellManager.TotalAbilityPoints);

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return state == value;
                case PrerequisiteComparison.NotEqual:
                    return state != value;
                case PrerequisiteComparison.GreaterThan:
                    return state > value;
                case PrerequisiteComparison.GreaterThanOrEqual:
                    return state >= value;
                case PrerequisiteComparison.LessThan:
                    return state < value;
                case PrerequisiteComparison.LessThanOrEqual:
                    return state <= value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.AbilityTierPoints}!");
                    return false;
            }
        }
    }
}
