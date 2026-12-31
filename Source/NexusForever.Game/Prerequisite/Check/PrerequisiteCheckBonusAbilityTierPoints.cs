using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Compare the character's item granted bonus ability tier points against the row's value.
    /// </summary>
    /// <remarks>
    /// The client's handler reads its own accumulator and hands it to the unsigned comparator; the
    /// server holds the value unsigned and inside 0..7, so the two always agree.
    ///
    /// Both shipped rows - 28559, the cast gate of <c>Ability Tier Point Unlock</c>, and the
    /// apparently unused 43417 - are comparison id 5 against 7, i.e. a strict
    /// <c>bonusAbilityPoints &lt; 7</c>, so the 8th grant is refused. objectId is not read by the
    /// client's handler.
    /// </remarks>
    [PrerequisiteCheck(PrerequisiteType.BonusAbilityTierPoints)]
    public class PrerequisiteCheckBonusAbilityTierPoints : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckBonusAbilityTierPoints> log;

        public PrerequisiteCheckBonusAbilityTierPoints(
            ILogger<PrerequisiteCheckBonusAbilityTierPoints> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            uint state = player.SpellManager.BonusAbilityPoints;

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
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.BonusAbilityTierPoints}!");
                    return false;
            }
        }
    }
}
