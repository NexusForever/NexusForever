using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.PublicEvent;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Shared.Game;

namespace NexusForever.Game.PublicEvent
{
    public class LiveEventManager : ILiveEventManager
    {
        private IBaseMap map;

        private readonly Dictionary<IPublicEventSchedule, UpdateTimer> scheduledLiveEvents = [];

        #region Dependency Injection

        private readonly ILogger<LiveEventManager> log;
        private readonly IPublicEventTemplateManager publicEventTemplateManager;

        public LiveEventManager(
            ILogger<LiveEventManager> log,
            IPublicEventTemplateManager publicEventTemplateManager)
        {
            this.log                        = log;
            this.publicEventTemplateManager = publicEventTemplateManager;
        }

        #endregion

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            foreach (KeyValuePair<IPublicEventSchedule, UpdateTimer> scheduledLiveEvent in scheduledLiveEvents)
            {
                scheduledLiveEvent.Value.Update(lastTick);
                if (!scheduledLiveEvent.Value.HasElapsed)
                    continue;

                StartLiveEvent(scheduledLiveEvent.Key.Template, scheduledLiveEvent.Key.Length, addPlayers: true);
                scheduledLiveEvents.Remove(scheduledLiveEvent.Key);
            }
        }
        
        /// <summary>
        /// Schedule or start live events for <see cref="IBaseMap"/>.
        /// </summary>
        /// <remarks>
        /// Any events with previous executions that finished prematurely will be started.
        /// Any events with future executions will be scheduled to start.
        /// </remarks>
        public void Initialise(IBaseMap map)
        {
            this.map = map;

            foreach (IPublicEventSchedule schedule in publicEventTemplateManager.GetEventSchedules()
                .Where(s => s.Template.Entry.PublicEventTypeEnum == PublicEventType.LiveEvent))
            {
                // ensure event wasn't stopped prematurely, start event from previous execution rather than next execution
                DateTimeOffset? previousExecution = schedule.GetPreviousExecution();
                if (previousExecution != null)
                {
                    TimeSpan? remaining = schedule.Length - (DateTimeOffset.UtcNow - previousExecution);
                    if (remaining == null || remaining > TimeSpan.Zero)
                    {
                        StartLiveEvent(schedule.Template, schedule.Length - remaining.Value, addPlayers: false);
                        continue;
                    }
                }

                ScheduleLiveEvent(schedule);
            }
        }

        /// <summary>
        /// Schedule a live event to be executed.
        /// </summary>
        /// <param name="id">Public event id.</param>
        /// <remarks>
        /// If the public event id supplied doesn't belong to an event of type <see cref="PublicEventType.LiveEvent"/> it will be ignored.
        /// </remarks>
        public void ScheduleLiveEvent(uint id)
        {
            foreach (IPublicEventSchedule schedule in publicEventTemplateManager.GetEventSchedules(id)
                .Where(s => s.Template.Entry.PublicEventTypeEnum == PublicEventType.LiveEvent))
                ScheduleLiveEvent(schedule);
        }

        private void ScheduleLiveEvent(IPublicEventSchedule schedule)
        {
            DateTimeOffset? nextExecution = schedule.GetNextExecution();
            if (nextExecution == null)
            {
                log.LogTrace("No next execution for scheduled live event {liveEventId}.", schedule.Template.Entry.LiveEventIdLifetime);
                return;
            }

            if (scheduledLiveEvents.ContainsKey(schedule))
            {
                log.LogTrace("Scheduled live event {liveEventId} on map {mapId} is already scheduled.", schedule.Template.Entry.LiveEventIdLifetime, map.Entry.Id);
                return;
            }

            scheduledLiveEvents.Add(schedule, new UpdateTimer(nextExecution.Value - DateTimeOffset.UtcNow));
            log.LogTrace("Scheduled live event {liveEventId} on map {mapId}.", schedule.Template.Entry.LiveEventIdLifetime, map.Entry.Id);
        }

        /// <summary>
        /// Starts a live event on the map.
        /// </summary>
        /// <remarks>
        /// The event is not started if an event with the same id is already active on the map.
        /// </remarks>
        /// <param name="id">Public event id.</param>
        /// <param name="length">The duration of the live event.</param>
        /// <param name="addPlayers"><see langword="true"/> to add players who are not loading to the event; otherwise, <see langword="false"/>.</param>
        public void StartLiveEvent(uint id, TimeSpan length, bool addPlayers)
        {
            IPublicEventTemplate template = publicEventTemplateManager.GetTemplate(id);
            if (template == null)
            {
                log.LogWarning("Public event {id} does not exist.", id);
                return;
            }

            if (template.Entry.PublicEventTypeEnum != PublicEventType.LiveEvent)
            {
                log.LogWarning("Public event {id} is not of type {liveEventType}.", template.Entry.Id, PublicEventType.LiveEvent);
                return;
            }

            StartLiveEvent(template, length, addPlayers);
        }
        
        private void StartLiveEvent(IPublicEventTemplate template, TimeSpan length, bool addPlayers)
        {
            IPublicEvent liveEvent = map.PublicEventManager.GetEvent(template.Entry.Id);
            if (liveEvent != null)
            {
                log.LogWarning("Live event {liveEventId} is already active on map {mapId}.", template.Entry.LiveEventIdLifetime, map.Entry.Id);
                return;
            }

            log.LogTrace("Starting live event {liveEventId} on map {mapId}.", template.Entry.LiveEventIdLifetime, map.Entry.Id);

            liveEvent = map.PublicEventManager.CreateEvent(template.Entry.Id);
            liveEvent.SetLength(length);
            liveEvent.SetPhase(0);

            if (addPlayers)
            {
                log.LogTrace("Adding players to live event {liveEventId} on map {mapId}.", template.Entry.LiveEventIdLifetime, map.Entry.Id);

                foreach (IPlayer player in map.PlayerManager
                    .Where(p => !p.IsLoading))
                    liveEvent.JoinEvent(player, Static.PublicEvent.PublicEventTeam.PublicTeam);
            }
        }

        /// <summary>
        /// Prematurely stops a live event on the map.
        /// </summary>
        /// <param name="id">Public event id.</param>
        public void StopLiveEvent(uint id)
        {
            IPublicEventTemplate template = publicEventTemplateManager.GetTemplate(id);
            if (template == null)
            {
                log.LogWarning("Public event {id} does not exist.", id);
                return;
            }

            if (template.Entry.PublicEventTypeEnum != PublicEventType.LiveEvent)
            {
                log.LogWarning("Public event {id} is not of type {liveEventType}.", template.Entry.Id, PublicEventType.LiveEvent);
                return;
            }

            IPublicEvent liveEvent = map.PublicEventManager.GetEvent(template.Entry.Id);
            liveEvent.Finish(null);
        }

        /// <summary>
        /// Add <see cref="IPlayer"/> to all live events currently running on <see cref="IBaseMap"/>.
        /// </summary>
        public void AddToLiveEvents(IPlayer player)
        {
            foreach (IPublicEvent publicEvent in map.PublicEventManager.GetEvents()
                .Where(e => e.Type == PublicEventType.LiveEvent))
                publicEvent.JoinEvent(player, Static.PublicEvent.PublicEventTeam.PublicTeam);
        }
    }
}
