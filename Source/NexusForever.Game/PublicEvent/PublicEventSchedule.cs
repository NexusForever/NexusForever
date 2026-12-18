using NexusForever.Game.Abstract.PublicEvent;
using Quartz;

namespace NexusForever.Game.PublicEvent
{
    public class PublicEventSchedule : IPublicEventSchedule
    {
        public IPublicEventTemplate Template { get; private set; }
        public TimeSpan Length { get; private set; }

        private CronExpression expression;

        /// <summary>
        /// Initialises the public event schedule.
        /// </summary>
        /// <remarks>
        /// The start expression is evaluated using the UTC time zone.
        /// </remarks>
        /// <param name="template">The public event template.</param>
        /// <param name="startExpression">The Quartz cron expression defining the schedule.</param>
        /// <param name="length">The schedule length in seconds.</param>
        public void Initialise(IPublicEventTemplate template, string startExpression, uint length)
        {
            Template = template;

            expression = new CronExpression(startExpression)
                .WithTimeZone(TimeZoneInfo.Utc);

            Length = TimeSpan.FromSeconds(length);
        }

        /// <summary>
        /// Gets the next scheduled execution time.
        /// </summary>
        /// <returns>
        /// The next execution time, or <see langword="null"/> if no execution is scheduled.
        /// </returns>
        public DateTimeOffset? GetNextExecution()
        {
            return expression.GetNextValidTimeAfter(DateTimeOffset.UtcNow);
        }

        /// <summary>
        /// Gets the previous execution time.
        /// </summary>
        /// <returns>
        /// The previous execution time; <see langword="null"/> if no previous execution exists.
        /// </returns>
        public DateTimeOffset? GetPreviousExecution()
        {
            return expression.GetPreviousValidTimeBefore(DateTimeOffset.UtcNow);
        }
    }
}
