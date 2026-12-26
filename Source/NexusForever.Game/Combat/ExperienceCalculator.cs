using System.Collections.Immutable;
using NexusForever.Database;
using NexusForever.Database.World;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable.Static;

namespace NexusForever.Game.Combat
{
    public class ExperienceCalculator : IExperienceCalculator
    {
        private float[] baseXp;
        private float[] levelMultipliers;

        private int minDifferential;
        private int maxDifferential;

        #region Dependency Injection

        private readonly IDatabaseManager databaseManager;

        public ExperienceCalculator(
            IDatabaseManager databaseManager)
        {
            this.databaseManager = databaseManager;
        }

        #endregion

        /// <summary>
        /// Initialise experience calculator with models the database.
        /// </summary>
        public void Initialise()
        {
            WorldDatabase database = databaseManager.GetDatabase<WorldDatabase>();

            InitialiseExperienceBases(database);
            InitialiseExperienceDifferentials(database);
        }

        private void InitialiseExperienceBases(WorldDatabase database)
        {
            var entries = database.GetExperienceBases();

            uint maxLevel = entries.Max(e => e.Level);
            baseXp = new float[maxLevel + 1];

            foreach (ExperienceBaseModel entry in entries)
                baseXp[entry.Level] = entry.Base;
        }

        private void InitialiseExperienceDifferentials(WorldDatabase database)
        {
            ImmutableList<ExperienceDifferentialModel> entries = database.GetExperienceDifferentials();

            minDifferential = entries.Min(e => e.Differential);
            maxDifferential = entries.Max(e => e.Differential);

            levelMultipliers = new float[maxDifferential - minDifferential + 1];

            foreach (ExperienceDifferentialModel entry in entries)
                levelMultipliers[entry.Differential - minDifferential] = entry.Multiplier;
        }

        private float GetBaseCreatureXp(uint level)
        {
            return level < baseXp.Length ? baseXp[level] : 0f;
        }

        private float GetLevelMultiplier(int differential)
        {
            differential = Math.Clamp(differential, minDifferential, maxDifferential);
            return levelMultipliers[differential - minDifferential];
        }

        /// <summary>
        /// Calculate experience gained when <see cref="IPlayer"/> kills <see cref="IUnitEntity"/>.
        /// </summary>
        public uint CalculateCreatureXp(IUnitEntity creature, IPlayer player)
        {
            if ((creature.CreatureInfo.Entry.Flags & CreatureFlags.NoAI) != 0)
                return 0;

            float xpMultiplier = creature.GetPropertyValue(Property.XpMultiplier);
            if (xpMultiplier <= 0f)
                return 0;

            int levelDifference = (int)creature.Level - (int)player.Level;

            float levelMultiplier = GetLevelMultiplier(levelDifference);
            if (levelMultiplier <= 0f)
                return 0;

            float baseXp = GetBaseCreatureXp(creature.Level);

            return (uint)(baseXp * xpMultiplier * levelMultiplier);
        }
    }
}
