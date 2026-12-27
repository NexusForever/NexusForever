using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Configuration.Model;
using NexusForever.Database.World.Model;
using NLog;

namespace NexusForever.Database.World
{
    [Database(DatabaseType.World)]
    public class WorldDatabase : IDatabase
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private IConnectionString config;

        public void Initialise(IConnectionString connectionString)
        {
            config = connectionString;
        }

        public void Migrate()
        {
            using var context = new WorldContext(config);

            List<string> migrations = context.Database.GetPendingMigrations().ToList();
            if (migrations.Count > 0)
            {
                log.Info($"Applying {migrations.Count} authentication database migration(s)...");
                foreach (string migration in migrations)
                    log.Info(migration);

                context.Database.Migrate();
            }
        }

        private IQueryable<EntityModel> EntitiesInclude(IQueryable<EntityModel> entities)
        {
            return entities
                .Include(e => e.EntityEmote)
                .Include(e => e.EntityEvent)
                .Include(e => e.EntityProperty)
                .Include(e => e.EntityScript)
                .Include(e => e.EntitySpline)
                .Include(e => e.EntityStat)
                .Include(e => e.EntityVendor)
                .Include(e => e.EntityVendorCategory)
                .Include(e => e.EntityVendorItem);
                
        }

        public ImmutableList<EntityModel> GetEntities(ushort world)
        {
            using var context = new WorldContext(config);
            return EntitiesInclude(context.Entity.Where(e => e.World == world && e.EntityEvent == null))
                .AsSplitQuery()
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<EntityModel> GetEntitiesPublicEvent(uint publicEventId)
        {
            using var context = new WorldContext(config);
            return EntitiesInclude(context.Entity.Where(e => e.EntityEvent != null && e.EntityEvent.EventId == publicEventId))
                .AsSplitQuery()
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<EntityModel> GetEntitiesWithSpline()
        {
            using var context = new WorldContext(config);
            return context.Entity.Where(e => e.EntitySpline != null)
                .Include(e => e.EntitySpline)
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<EntityModel> GetEntitiesWithoutArea()
        {
            using var context = new WorldContext(config);
            return context.Entity.Where(e => e.Area == 0)
                .AsNoTracking()
                .ToImmutableList();
        }

        public void UpdateEntities(IEnumerable<EntityModel> models)
        {
            using var context = new WorldContext(config);
            foreach (EntityModel model in models)
            {
                EntityEntry<EntityModel> entity = context.Attach(model);
                entity.State = EntityState.Modified;
            }

            context.SaveChanges();
        }

        public ImmutableList<TutorialModel> GetTutorialTriggers()
        {
            using var context = new WorldContext(config);
            return context.Tutorial.ToImmutableList();
        }

        public ImmutableList<DisableModel> GetDisables()
        {
            using var context = new WorldContext(config);
            return context.Disable.ToImmutableList();
        }

        public ImmutableList<StoreCategoryModel> GetStoreCategories()
        {
            using var context = new WorldContext(config);
            return context.StoreCategory
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<StoreOfferGroupModel> GetStoreOfferGroups()
        {
            using var context = new WorldContext(config);
            return context.StoreOfferGroup
                .Include(e => e.StoreOfferGroupCategory)
                .Include(e => e.StoreOfferItem)
                    .ThenInclude(e => e.StoreOfferItemData)
                .Include(e => e.StoreOfferItem)
                    .ThenInclude(e => e.StoreOfferItemPrice)
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<MapEntranceModel> GetMapEntrances()
        {
            using var context = new WorldContext(config);
            return context.MapEntrance
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<CreatureInfoPropertyModel> GetCreateInfoProperties()
        {
            using var context = new WorldContext(config);
            return context.CreatureInfoProperty
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<CreatureInfoStatModel> GetCreateInfoStats()
        {
            using var context = new WorldContext(config);
            return context.CreatureInfoStat
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<ItemLootModel> GetAllItemLootTables()
        {
            using var context = new WorldContext(config);
            return context.ItemLoot
                .Include(e => e.LootGroup)
                    .ThenInclude(e => e.Item)
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<EntityLootModel> GetAllEntityLootTables()
        {
            using var context = new WorldContext(config);
            return context.EntityLoot
                .Include(e => e.LootGroup)
                    .ThenInclude(e => e.Item)
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<LootGroupModel> GetLootGroupChildren(ulong parentId)
        {
            using var context = new WorldContext(config);
            return context.LootGroup.Where(i => i.ParentId == parentId)
                .Include(e => e.ChildGroup)
                    .ThenInclude(e => e.Item)
                .Include(e => e.Item)
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<LootGroupModel> GetLootGroups()
        {
            using var context = new WorldContext(config);
            return context.LootGroup
                .Include(g => g.Item)
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<ItemLootModel> GetItemLoot()
        {
            using var context = new WorldContext(config);
            return context.ItemLoot
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<EntityLootModel> GetEntityLoot()
        {
            using var context = new WorldContext(config);
            return context.EntityLoot
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<EventScheduleModel> GetEventSchedules()
        {
            using var context = new WorldContext(config);
            return context.EventSchedule
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<InstancePortalModel> GetInstancePortals()
        {
            using var context = new WorldContext(config);
            return context.InstancePortal
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<TriggerVolumeModel> GetTriggerVolumes()
        {
            using var context = new WorldContext(config);
            return context.TriggerVolume
                .Include(t => t.Bounds)
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<ExperienceBaseModel> GetExperienceBases()
        {
            using var context = new WorldContext(config);
            return context.ExperienceBase
                .AsNoTracking()
                .ToImmutableList();
        }

        public ImmutableList<ExperienceDifferentialModel> GetExperienceDifferentials()
        {
            using var context = new WorldContext(config);
            return context.ExperienceDifferential
                .AsNoTracking()
                .ToImmutableList();
        }
    }
}
