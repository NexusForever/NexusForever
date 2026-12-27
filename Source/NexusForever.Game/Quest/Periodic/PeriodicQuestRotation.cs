using NexusForever.Game.Abstract.Quest.Periodic;
using NexusForever.Game.Static.Quest;
using NexusForever.Shared;

namespace NexusForever.Game.Quest.Periodic
{
    public class PeriodicQuestRotation : IPeriodicQuestRotation
    {
        /// <summary>
        /// Current rotation seed.
        /// </summary>
        /// <remarks>
        /// This is sent to the client and is used to determine what quests are available for this rotation.
        /// </remarks>
        public ulong Seed { get; private set; }

        private DateTime nextDailyReset;
        private DateTime nextWeeklyReset;
        private DateTime nextMonthlyReset;
        private DateTime nextYearlyReset;

        private readonly Dictionary<uint, IPeriodicQuestRotationGroup> groups = [];

        #region Dependency Injection

        private readonly IFactory<IPeriodicQuestRotationGroup> periodicQuestRotationGroupFactory;

        public PeriodicQuestRotation(
            IFactory<IPeriodicQuestRotationGroup> periodicQuestRotationGroupFactory)
        {
            this.periodicQuestRotationGroupFactory = periodicQuestRotationGroupFactory;
        }

        #endregion

        /// <summary>
        /// Initialise the periodic quest rotation.
        /// </summary>
        /// <param name="date">The current date the start the rotation from.</param>
        public void Initialise(DateOnly date)
        {
            var epoch = new DateOnly(1601, 1, 1);
            Seed = (ulong)(date.DayNumber - epoch.DayNumber);

            DateTime resetToday = date.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);

            nextDailyReset   = resetToday.AddDays(1);
            nextWeeklyReset  = nextDailyReset.AddDays((DayOfWeek.Wednesday - nextDailyReset.DayOfWeek + 7) % 7);
            nextMonthlyReset = resetToday.AddDays(1 - resetToday.Day).AddMonths(1);
            // TODO: this might not be correct
            nextYearlyReset  = resetToday.AddDays(1 - resetToday.DayOfYear).AddYears(1);
        }

        /// <summary>
        /// Create and store a new <see cref="IPeriodicQuestRotationGroup"/> with the supplied group id and collection of quests offered for the current rotation.
        /// </summary>
        public void AddGroup(uint id, IEnumerable<uint> offers)
        {
            IPeriodicQuestRotationGroup group = periodicQuestRotationGroupFactory.Resolve();
            group.Initialise(id, offers);
            groups.Add(id, group);
        }

        /// <summary>
        /// Get the <see cref="IPeriodicQuestRotationGroup"/> with the supplied group id for the current rotation.
        /// </summary>
        public IPeriodicQuestRotationGroup GetGroup(uint id)
        {
            return groups.TryGetValue(id, out IPeriodicQuestRotationGroup group) ? group : null;
        }

        /// <summary>
        /// Get next reset <seealso cref="DateTime"/> for the specific <see cref="QuestRepeatPeriod"/>.
        /// </summary>
        public DateTime? GetNextReset(QuestRepeatPeriod period)
        {
            return period switch
            {
                QuestRepeatPeriod.Daily   => nextDailyReset,
                QuestRepeatPeriod.Weekly  => nextWeeklyReset,
                QuestRepeatPeriod.Monthly => nextMonthlyReset,
                QuestRepeatPeriod.Yearly  => nextYearlyReset,
                _ => null
            };
        }
    }
}
