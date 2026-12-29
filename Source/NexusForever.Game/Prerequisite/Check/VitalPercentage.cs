using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Shared comparison for the prerequisite types that check a <see cref="Vital"/> in percent of its maximum.
    /// </summary>
    internal static class VitalPercentage
    {
        /// <summary>
        /// Compares the <see cref="Vital"/> of the <see cref="IPlayer"/> in percent of its maximum with value.
        /// </summary>
        /// <remarks>
        /// The division is not guarded against a maximum of 0. An empty vital without a maximum is NaN, which only meets
        /// <see cref="PrerequisiteComparison.NotEqual"/>. "Shield at or above 0 percent" fails for a player without a shield because of this.
        /// </remarks>
        public static bool Meets(ILogger log, IPlayer player, PrerequisiteComparison comparison, uint value, Vital vital, PrerequisiteType type)
        {
            float percent = GetCurrent(player, vital) * 100f / GetMaximum(player, vital);

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return percent == value;
                case PrerequisiteComparison.NotEqual:
                    return percent != value;
                case PrerequisiteComparison.GreaterThan:
                    return percent > value;
                case PrerequisiteComparison.GreaterThanOrEqual:
                    return percent >= value;
                case PrerequisiteComparison.LessThan:
                    return percent < value;
                case PrerequisiteComparison.LessThanOrEqual:
                    return percent <= value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {type}!");
                    return false;
            }
        }

        private static float GetCurrent(IPlayer player, Vital vital)
        {
            switch (vital)
            {
                // health and shield are integer stats without a vital getter
                case Vital.Health:
                    return player.Health;
                case Vital.ShieldCapacity:
                    return player.Shield;
                default:
                    return player.GetVitalValue(vital);
            }
        }

        private static float GetMaximum(IPlayer player, Vital vital)
        {
            switch (vital)
            {
                case Vital.Health:
                    return player.MaxHealth;
                case Vital.ShieldCapacity:
                    return player.MaxShieldCapacity;
                case Vital.Resource0:
                    return player.GetPropertyValue(Property.ResourceMax0);
                case Vital.Resource1:
                    return player.GetPropertyValue(Property.ResourceMax1);
                case Vital.Resource2:
                    return player.GetPropertyValue(Property.ResourceMax2);
                case Vital.Resource3:
                    return player.GetPropertyValue(Property.ResourceMax3);
                case Vital.Resource4:
                    return player.GetPropertyValue(Property.ResourceMax4);
                case Vital.Resource5:
                    return player.GetPropertyValue(Property.ResourceMax5);
                case Vital.Resource6:
                    return player.GetPropertyValue(Property.ResourceMax6);
                case Vital.Resource7:
                    return player.GetPropertyValue(Property.ResourceMax7);
                case Vital.Focus:
                    return player.GetPropertyValue(Property.BaseFocusPool);
                default:
                    return 0f;
            }
        }
    }
}
