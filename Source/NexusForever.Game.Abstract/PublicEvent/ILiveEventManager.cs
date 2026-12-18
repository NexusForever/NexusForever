using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.PublicEvent
{
    public interface ILiveEventManager : IUpdate
    {
        /// <summary>
        /// Schedule or start live events for <see cref="IBaseMap"/>.
        /// </summary>
        /// <remarks>
        /// Any events with previous executions that finished prematurely will be started.
        /// Any events with future executions will be scheduled to start.
        /// </remarks>
        void Initialise(IBaseMap map);

        /// <summary>
        /// Schedule a live event to be executed.
        /// </summary>
        /// <param name="id">Public event id.</param>
        /// <remarks>
        /// If the public event id supplied doesn't belong to an event of type <see cref="PublicEventType.LiveEvent"/> it will be ignored.
        /// </remarks>
        public void ScheduleLiveEvent(uint id);

        /// <summary>
        /// Starts a live event on the map.
        /// </summary>
        /// <remarks>
        /// The event is not started if an event with the same id is already active on the map.
        /// </remarks>
        /// <param name="id">Public event id.</param>
        /// <param name="length">The duration of the live event.</param>
        /// <param name="addPlayers"><see langword="true"/> to add players who are not loading to the event; otherwise, <see langword="false"/>.</param>
        void StartLiveEvent(uint id, TimeSpan length, bool addPlayers);

        /// <summary>
        /// Prematurely stops a live event on the map.
        /// </summary>
        /// <param name="id">Public event id.</param>
        void StopLiveEvent(uint id);

        /// <summary>
        /// Add <see cref="IPlayer"/> to all live events currently running on <see cref="IBaseMap"/>.
        /// </summary>
        void AddToLiveEvents(IPlayer player);
    }
}
