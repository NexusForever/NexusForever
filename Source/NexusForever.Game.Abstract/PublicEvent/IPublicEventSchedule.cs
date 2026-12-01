namespace NexusForever.Game.Abstract.PublicEvent
{
    public interface IPublicEventSchedule
    {
        IPublicEventTemplate Template { get; }

        TimeSpan Length { get; }

        /// <summary>
        /// Initialises the public event schedule.
        /// </summary>
        /// <remarks>
        /// The start expression is evaluated using the UTC time zone.
        /// </remarks>
        /// <param name="template">The public event template.</param>
        /// <param name="startExpression">The Quartz cron expression defining the schedule.</param>
        /// <param name="length">The schedule length in seconds.</param>
        void Initialise(IPublicEventTemplate template, string expression, uint length);

        /// <summary>
        /// Gets the next scheduled execution time.
        /// </summary>
        /// <returns>
        /// The next execution time, or <see langword="null"/> if no execution is scheduled.
        /// </returns>
        DateTimeOffset? GetNextExecution();

        /// <summary>
        /// Gets the previous execution time.
        /// </summary>
        /// <returns>
        /// The previous execution time; <see langword="null"/> if no previous execution exists.
        /// </returns>
        DateTimeOffset? GetPreviousExecution();
    }
}
