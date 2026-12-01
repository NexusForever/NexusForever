using System;
using System.Linq;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Game.Static.RBAC;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.WorldServer.Command.Context;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Event, "A collection of commands to manage events.", "event")]
    public class EventCommandCategory : CommandCategory
    {
        [Command(Permission.EventLiveEvent, "A collection of commands to manage live events.", "live")]
        public class EventLiveEventCommandCategory : CommandCategory
        {
            [Command(Permission.EventLiveEventStart, "Start a live event.", "start")]
            public void HandleEventLiveEventStart(ICommandContext context,
                [Parameter("Id of the live event to start.")]
                uint id,
                [Parameter("Length of the live event in seconds.")]
                uint length)
            {
                PublicEventEntry entry = GameTableManager.Instance.PublicEvent.Entries
                    .SingleOrDefault(e => e.LiveEventIdLifetime == id && e.PublicEventTypeEnum == PublicEventType.LiveEvent);
                if (entry == null)
                {
                    context.SendError($"Live event {id} not found.");
                    return;
                }

                context.Invoker.Map.LiveEventManager.StartLiveEvent(entry.Id, TimeSpan.FromSeconds(length), true);
                context.SendMessage($"Started live event {id}");
            }

            [Command(Permission.EventLiveEventStart, "Stop a live event.", "stop")]
            public void HandleEventLiveEventStop(ICommandContext context,
                [Parameter("Id of the live event to stop.")]
                uint id)
            {
                PublicEventEntry entry = GameTableManager.Instance.PublicEvent.Entries
                    .SingleOrDefault(e => e.LiveEventIdLifetime == id && e.PublicEventTypeEnum == PublicEventType.LiveEvent);
                if (entry == null)
                {
                    context.SendError($"Live event {id} not found.");
                    return;
                }

                context.Invoker.Map.LiveEventManager.StopLiveEvent(entry.Id);
                context.SendMessage($"Stopped live event {id}");
            }
        }
    }
}
