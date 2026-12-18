using Microsoft.Extensions.Logging;
using NexusForever.Database;
using NexusForever.Database.World;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.PublicEvent;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.PublicEvent
{
    public class PublicEventTemplateManager : IPublicEventTemplateManager
    {
        private readonly Dictionary<uint, IPublicEventTemplate> templates = [];
        private readonly Dictionary<uint, List<IPublicEventSchedule>> schedules = [];

        #region Dependency Injection

        private readonly ILogger<PublicEventTemplateManager> log;

        private readonly IGameTableManager gameTableManager;
        private readonly IFactory<IPublicEventTemplate> templateFactory;
        private readonly IDatabaseManager databaseManager;

        public PublicEventTemplateManager(
            ILogger<PublicEventTemplateManager> log,
            IGameTableManager gameTableManager,
            IFactory<IPublicEventTemplate> templateFactory,
            IDatabaseManager databaseManager)
        {
            this.log = log;

            this.gameTableManager = gameTableManager;
            this.templateFactory  = templateFactory;
            this.databaseManager  = databaseManager;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="PublicEventManager"/>.
        /// </summary>
        /// <remarks>
        /// Will load all public events from the game table and create templates for them.
        /// </remarks>
        public void Initialise()
        {
            log.LogInformation("Loading public events...");

            foreach (PublicEventEntry entry in gameTableManager.PublicEvent.Entries)
            {
                IPublicEventTemplate template = templateFactory.Resolve();
                template.Initialise(entry);
                templates.Add(entry.Id, template);
            }

            foreach (EventScheduleModel model in databaseManager.GetDatabase<WorldDatabase>()
                .GetEventSchedules())
            {
                if (!templates.TryGetValue(model.Id, out IPublicEventTemplate template))
                    continue;

                if (!schedules.TryGetValue(template.Entry.Id, out List<IPublicEventSchedule> eventSchedules))
                {
                    eventSchedules = new List<IPublicEventSchedule>();
                    schedules.Add(template.Entry.Id, eventSchedules);
                }

                var eventSchedule = new PublicEventSchedule();
                eventSchedule.Initialise(template, model.StartExpression, model.Length);
                eventSchedules.Add(eventSchedule);

                log.LogTrace("Loaded schedule for public event {id}.", template.Entry.Id);
            }

            log.LogInformation("Loaded {count} public events.", templates.Count);
        }

        /// <summary>
        /// Return <see cref="IPublicEventTemplate"/> with supplied id.
        /// </summary>
        public IPublicEventTemplate GetTemplate(uint id)
        {
            return templates.TryGetValue(id, out IPublicEventTemplate template) ? template : null;
        }

        public IEnumerable<IPublicEventSchedule> GetEventSchedules(uint id)
        {
            return schedules.TryGetValue(id, out List<IPublicEventSchedule> eventSchedules) ? eventSchedules : [];
        }

        public IEnumerable<IPublicEventSchedule> GetEventSchedules()
        {
            return schedules.Values.SelectMany(s => s);
        }
    }
}
