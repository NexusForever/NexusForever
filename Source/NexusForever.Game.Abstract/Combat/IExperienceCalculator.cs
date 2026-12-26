using NexusForever.Game.Abstract.Entity;

namespace NexusForever.Game.Abstract.Combat
{
    public interface IExperienceCalculator
    {
        /// <summary>
        /// Initialise experience calculator with models the database.
        /// </summary>
        void Initialise();

        /// <summary>
        /// Calculate experience gained when <see cref="IPlayer"/> kills <see cref="IUnitEntity"/>.
        /// </summary>
        uint CalculateCreatureXp(IUnitEntity creature, IPlayer player);
    }
}
