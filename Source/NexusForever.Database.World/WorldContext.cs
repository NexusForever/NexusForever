using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NexusForever.Database.Configuration.Model;
using NexusForever.Database.World.Configuration;
using NexusForever.Database.World.Model;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Game.Static.Loot;
using NexusForever.Game.Static.Volume;

namespace NexusForever.Database.World
{
    public class WorldContext : DbContext
    {
        public DbSet<CreatureInfoPropertyModel> CreatureInfoProperty { get; set; }
        public DbSet<CreatureInfoStatModel> CreatureInfoStat { get; set; }
        public DbSet<DisableModel> Disable { get; set; }
        public DbSet<EntityModel> Entity { get; set; }
        public DbSet<EntityEmoteModel> Emote { get; set; }
        public DbSet<EntityEventModel> EntityEvent { get; set; }
        public DbSet<EntityLootModel> EntityLoot { get; set; }
        public DbSet<EntityPropertyModel> EntityProperty { get; set; }
        public DbSet<EntityScriptModel> EntityScript { get; set; }
        public DbSet<EntitySplineModel> EntitySpline { get; set; }
        public DbSet<EntityStatModel> EntityStat { get; set; }
        public DbSet<EntityVendorModel> EntityVendor { get; set; }
        public DbSet<EntityVendorCategoryModel> EntityVendorCategory { get; set; }
        public DbSet<EntityVendorItemModel> EntityVendorItem { get; set; }
        public DbSet<EventScheduleModel> EventSchedule { get; set; }
        public DbSet<ExperienceBaseModel> ExperienceBase { get; set; }
        public DbSet<ExperienceDifferentialModel> ExperienceDifferential { get; set; }
        public DbSet<InstancePortalModel> InstancePortal { get; set; }
        public DbSet<ItemLootModel> ItemLoot { get; set; }
        public DbSet<LootGroupModel> LootGroup { get; set; }
        public DbSet<LootItemModel> LootItem { get; set; }
        public DbSet<MapEntranceModel> MapEntrance { get; set; }
        public DbSet<StoreCategoryModel> StoreCategory { get; set; }
        public DbSet<StoreOfferGroupModel> StoreOfferGroup { get; set; }
        public DbSet<StoreOfferGroupCategoryModel> StoreOfferGroupCategory { get; set; }
        public DbSet<StoreOfferItemModel> StoreOfferItem { get; set; }
        public DbSet<StoreOfferItemDataModel> StoreOfferItemData { get; set; }
        public DbSet<StoreOfferItemPriceModel> StoreOfferItemPrice { get; set; }
        public DbSet<TriggerVolumeModel> TriggerVolume { get; set; }
        public DbSet<TriggerVolumeBoundModel> TriggerVolumeBound { get; set; }
        public DbSet<TutorialModel> Tutorial { get; set; }
        public DbSet<VersionModel> Version { get; set; }

        private readonly IConnectionString config;

        public WorldContext(IConnectionString config)
        {
            this.config = config;
        }

        public WorldContext(DbContextOptions<WorldContext> options)
            : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseConfiguration(config);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CreatureInfoPropertyModel>(entity =>
            {
                entity.ToTable("creature_info_property");

                entity.HasKey(e => new { e.CreatureId, e.Property })
                    .HasName("PRIMARY");

                entity.Property(e => e.CreatureId)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned");

                entity.Property(e => e.Property)
                    .HasColumnName("property")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasConversion<EnumToNumberConverter<Property, byte>>();

                entity.Property(e => e.Value)
                    .HasColumnName("value")
                    .HasColumnType("float");
            });

            modelBuilder.Entity<CreatureInfoStatModel>(entity =>
            {
                entity.HasKey(e => new { e.CreatureId, e.Stat })
                    .HasName("PRIMARY");

                entity.ToTable("creature_info_stat");

                entity.Property(e => e.CreatureId)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned");

                entity.Property(e => e.Stat)
                    .HasColumnName("stat")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasConversion<EnumToNumberConverter<Stat, byte>>();

                entity.Property(e => e.Value)
                    .HasColumnName("value")
                    .HasColumnType("float");
            });

            modelBuilder.Entity<DisableModel>(entity =>
            {
                entity.ToTable("disable");

                entity.HasKey(e => new { e.Type, e.ObjectId })
                    .HasName("PRIMARY");

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ObjectId)
                    .HasColumnName("objectId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Note)
                    .IsRequired()
                    .HasColumnName("note")
                    .HasColumnType("varchar(500)")
                    .HasDefaultValue("");
            });

            modelBuilder.Entity<EntityEmoteModel>(entity =>
            {
                entity.ToTable("entity_emote");

                entity.HasKey(e => new { e.Id, e.EmoteId })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.EmoteId)
                    .HasColumnName("emoteId")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.Entity)
                    .WithOne(p => p.EntityEmote)
                    .HasForeignKey<EntityEmoteModel>(d => d.Id)
                    .HasConstraintName("FK__entity_emote_id__entity_id");
            });

            modelBuilder.Entity<EntityEventModel>(entity =>
            {
                entity.ToTable("entity_event");

                entity.HasKey(e => new { e.Id, e.EventId, e.Phase })
                    .HasName("PRIMARY");

                entity.HasIndex(e => e.EventId);

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Phase)
                    .HasColumnName("phase")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.EventId)
                    .HasColumnName("eventId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.Entity)
                    .WithOne(p => p.EntityEvent)
                    .HasForeignKey<EntityEventModel>(d => d.Id)
                    .HasConstraintName("FK__entity_event_id__entity_id");
            });

            modelBuilder.Entity<EntityLootModel>(entity =>
            {
                entity.ToTable("entity_loot");

                entity.HasKey(e => new { e.Id, e.LootGroupId })
                    .HasName("PRIMARY");

                entity.Property(e => e.LootGroupId)
                    .HasColumnName("lootGroupId")
                    .HasColumnType("bigint(20) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Comment)
                    .HasColumnName("comment")
                    .HasColumnType("varchar(200)")
                    .HasDefaultValue("");
            });

            modelBuilder.Entity<EntityModel>(entity =>
            {
                entity.ToTable("entity");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ActivePropId)
                    .HasColumnName("activePropId")
                    .HasColumnType("bigint(20) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Area)
                    .HasColumnName("area")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Creature)
                    .HasColumnName("creature")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.DisplayInfo)
                    .HasColumnName("displayInfo")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Faction1)
                    .HasColumnName("faction1")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Faction2)
                    .HasColumnName("faction2")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.OutfitInfo)
                    .HasColumnName("outfitInfo")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.QuestChecklistIdx)
                    .HasColumnName("questChecklistIdx")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Rx)
                    .HasColumnName("rx")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Ry)
                    .HasColumnName("ry")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Rz)
                    .HasColumnName("rz")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(EntityType.NonPlayer)
                    .HasConversion<EnumToNumberConverter<EntityType, byte>>();

                entity.Property(e => e.World)
                    .HasColumnName("world")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.WorldSocketId)
                    .HasColumnName("worldSocketId")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.PlugId)
                    .HasColumnName("plugId")
                    .HasColumnType("smallint(5) unsigned");

                entity.Property(e => e.X)
                    .HasColumnName("x")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Y)
                    .HasColumnName("y")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Z)
                    .HasColumnName("z")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Mode)
                    .HasColumnName("mode")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasConversion<EnumToNumberConverter<ModeType, byte>>();
            });

            modelBuilder.Entity<EntityPropertyModel>(entity =>
            {
                entity.ToTable("entity_property");

                entity.HasKey(e => new { e.Id, e.Property })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Property)
                    .HasColumnName("property")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasConversion<EnumToNumberConverter<Property, byte>>();

                entity.Property(e => e.Value)
                    .HasColumnName("value")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.Entity)
                    .WithMany(p => p.EntityProperty)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__entity_property_id__entity_id");
            });

            modelBuilder.Entity<EntityScriptModel>(entity =>
            {
                entity.ToTable("entity_script");

                entity.HasKey(e => new { e.Id, e.ScriptName })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ScriptName)
                    .HasColumnName("scriptName")
                    .HasColumnType("varchar(150)")
                    .HasDefaultValue("");

                entity.HasOne(d => d.Entity)
                    .WithMany(p => p.EntityScript)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__entity_script_id__entity_id");
            });

            modelBuilder.Entity<EntitySplineModel>(entity =>
            {
                entity.ToTable("entity_spline");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Fx)
                    .HasColumnName("fx")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Fy)
                    .HasColumnName("fy")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Fz)
                    .HasColumnName("fz")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Mode)
                    .HasColumnName("mode")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(SplineMode.OneShot)
                    .HasConversion<EnumToNumberConverter<SplineMode, byte>>();

                entity.Property(e => e.Speed)
                    .HasColumnName("speed")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Offset)
                    .HasColumnName("offset")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.SplineId)
                    .HasColumnName("splineId")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.Entity)
                    .WithOne(p => p.EntitySpline)
                    .HasForeignKey<EntitySplineModel>(d => d.Id)
                    .HasConstraintName("FK__entity_spline_id__entity_id");
            });

            modelBuilder.Entity<EntityStatModel>(entity =>
            {
                entity.HasKey(e => new { e.Id, e.Stat })
                    .HasName("PRIMARY");

                entity.ToTable("entity_stats");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Stat)
                    .HasColumnName("stat")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Value)
                    .HasColumnName("value")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.Entity)
                    .WithMany(p => p.EntityStat)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__entity_stats_stat_id_entity_id");
            });

            modelBuilder.Entity<EntityVendorModel>(entity =>
            {
                entity.ToTable("entity_vendor");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.BuyPriceMultiplier)
                    .HasColumnName("buyPriceMultiplier")
                    .HasColumnType("float")
                    .HasDefaultValue(1f);

                entity.Property(e => e.SellPriceMultiplier)
                    .HasColumnName("sellPriceMultiplier")
                    .HasColumnType("float")
                    .HasDefaultValue(1f);

                entity.HasOne(d => d.Entity)
                    .WithOne(p => p.EntityVendor)
                    .HasForeignKey<EntityVendorModel>(d => d.Id)
                    .HasConstraintName("FK__entity_vendor_id__entity_id");
            });

            modelBuilder.Entity<EntityVendorCategoryModel>(entity =>
            {
                entity.HasKey(e => new { e.Id, e.Index })
                    .HasName("PRIMARY");

                entity.ToTable("entity_vendor_category");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Index)
                    .HasColumnName("index")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.LocalisedTextId)
                    .HasColumnName("localisedTextId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.Entity)
                    .WithMany(p => p.EntityVendorCategory)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__entity_vendor_category_id__entity_id");
            });

            modelBuilder.Entity<EntityVendorItemModel>(entity =>
            {
                entity.HasKey(e => new { e.Id, e.Index })
                    .HasName("PRIMARY");

                entity.ToTable("entity_vendor_item");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Index)
                    .HasColumnName("index")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.CategoryIndex)
                    .HasColumnName("categoryIndex")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ItemType)
                    .HasColumnName("itemType")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ItemId)
                    .HasColumnName("itemId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.RewardOption)
                    .HasColumnName("rewardOption")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.StockCount)
                    .HasColumnName("stockCount")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.PreqrequisiteId)
                    .HasColumnName("preqrequisiteId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ExchangeRate)
                    .HasColumnName("exchangeRate")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.CircuitData)
                    .HasColumnName("circuitData")
                    .HasColumnType("bigint(20) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.GlyphData)
                    .HasColumnName("glyphData")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Flags)
                    .HasColumnName("flags")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ExtraCost1Type)
                    .HasColumnName("extraCost1Type")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(ItemExtraCostType.None)
                    .HasConversion<EnumToNumberConverter<ItemExtraCostType, byte>>();
                
                entity.Property(e => e.ExtraCost1Quantity)
                    .HasColumnName("extraCost1Quantity")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);
                
                entity.Property(e => e.ExtraCost1ItemOrCurrencyId)
                    .HasColumnName("extraCost1ItemOrCurrencyId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);
                
                entity.Property(e => e.ExtraCost2Type)
                    .HasColumnName("extraCost2Type")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(ItemExtraCostType.None)
                    .HasConversion<EnumToNumberConverter<ItemExtraCostType, byte>>();

                entity.Property(e => e.ExtraCost2Quantity)
                    .HasColumnName("extraCost2Quantity")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);
                
                entity.Property(e => e.ExtraCost2ItemOrCurrencyId)
                    .HasColumnName("extraCost2ItemOrCurrencyId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.Entity)
                    .WithMany(p => p.EntityVendorItem)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__entity_vendor_item_id__entity_id");
            });

            modelBuilder.Entity<EventScheduleModel>(entity =>
            {
                entity.ToTable("event_schedule");

                entity.HasKey(e => new { e.Id, e.StartExpression })
                    .HasName("PRIMARY");

                entity.HasIndex(e => e.Id);

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned");

                entity.Property(e => e.StartExpression)
                    .HasColumnName("startExpression")
                    .HasColumnType("varchar(64)")
                    .IsRequired();

                entity.Property(e => e.Length)
                    .HasColumnName("length")
                    .HasColumnType("int(10) unsigned");

                entity.Property(e => e.Description)
                    .HasColumnName("description")
                    .HasColumnType("varchar(512)");
            });

            modelBuilder.Entity<InstancePortalModel>(entity =>
            {
                entity.ToTable("instance_portal");

                entity.HasKey(e => e.Id);

                entity.HasIndex(e => e.TriggerVolumeId)
                    .IsUnique();

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned");

                entity.Property(e => e.WorldId)
                    .HasColumnName("worldId")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(null);

                entity.Property(e => e.TriggerVolumeId)
                    .HasColumnName("triggerVolumeId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(null);

                entity.HasOne<TriggerVolumeModel>()
                    .WithMany()
                    .HasForeignKey(e => e.TriggerVolumeId)
                    .HasConstraintName("FK__instance_portal_triggerVolumeId__trigger_volume_id");
            });

            modelBuilder.Entity<ItemLootModel>(entity =>
            {
                entity.ToTable("item_loot");

                entity.HasKey(e => new { e.Id, e.LootGroupId })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.LootGroupId)
                    .HasColumnName("lootGroupId")
                    .HasColumnType("bigint(20) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Comment)
                    .HasColumnName("comment")
                    .HasColumnType("varchar(200)")
                    .HasDefaultValue("");
            });

            modelBuilder.Entity<LootGroupModel>(entity =>
            {
                entity.ToTable("loot_group");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("bigint(20) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ParentId)
                    .HasColumnName("parentId")
                    .HasColumnType("bigint(20) unsigned")
                    .HasDefaultValue(null);

                entity.Property(e => e.Probability)
                    .HasColumnName("probability")
                    .HasColumnType("float")
                    .HasDefaultValue(100);

                entity.Property(e => e.MinCount)
                    .HasColumnName("minCount")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.MaxCount)
                    .HasColumnName("maxCount")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ConditionType)
                    .HasColumnName("conditionType")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(LootConditionType.None)
                    .HasConversion<EnumToNumberConverter<LootConditionType, byte>>();

                entity.Property(e => e.Condition)
                    .HasColumnName("condition")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Comment)
                    .HasColumnName("comment")
                    .HasColumnType("varchar(200)")
                    .HasDefaultValue("");

                entity.HasOne(d => d.Parent)
                    .WithMany(p => p.ChildGroup)
                    .HasForeignKey(d => d.ParentId)
                    .HasConstraintName("FK__loot_group_parentId__loot_group_id")
                    .IsRequired(false);
            });

            modelBuilder.Entity<LootItemModel>(entity =>
            {
                entity.ToTable("loot_item");

                entity.HasKey(e => new { e.Id, e.Type, e.StaticId })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("bigint(20) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(LootItemType.StaticItem)
                    .HasConversion<EnumToNumberConverter<LootItemType, byte>>();

                entity.Property(e => e.StaticId)
                    .HasColumnName("staticId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Probability)
                    .HasColumnName("probability")
                    .HasColumnType("float")
                    .HasDefaultValue(100);

                entity.Property(e => e.MinCount)
                    .HasColumnName("minCount")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.MaxCount)
                    .HasColumnName("maxCount")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Comment)
                    .HasColumnName("comment")
                    .HasColumnType("varchar(200)")
                    .HasDefaultValue("");

                entity.HasOne(d => d.LootGroup)
                    .WithMany(e => e.Item)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__loot_item_id__loot_group_id");
            });

            modelBuilder.Entity<MapEntranceModel>(entity =>
            {
                entity.ToTable("map_entrance");

                entity.HasKey(e => new { e.MapId, e.Team })
                    .HasName("PRIMARY");

                entity.Property(e => e.MapId)
                    .HasColumnName("mapId")
                    .HasColumnType("int(10) unsigned");

                entity.Property(e => e.Team)
                    .HasColumnName("team")
                    .HasColumnType("tinyint(3) unsigned");

                entity.Property(e => e.WorldLocationId)
                    .HasColumnName("worldLocationId")
                    .HasColumnType("int(10) unsigned");
            });

            modelBuilder.Entity<StoreCategoryModel>(entity =>
            {
                entity.ToTable("store_category");

                entity.HasIndex(e => e.ParentId)
                    .HasDatabaseName("parentId");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Description)
                    .IsRequired()
                    .HasColumnName("description")
                    .HasColumnType("varchar(150)")
                    .HasDefaultValue("");

                entity.Property(e => e.Index)
                    .HasColumnName("index")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(1);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasColumnName("name")
                    .HasColumnType("varchar(50)")
                    .HasDefaultValue("");

                entity.Property(e => e.ParentId)
                    .HasColumnName("parentId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(26);

                entity.Property(e => e.Visible)
                    .HasColumnName("visible")
                    .HasColumnType("tinyint(1) unsigned")
                    .HasDefaultValue(0);
            });

            modelBuilder.Entity<StoreOfferGroupModel>(entity =>
            {
                entity.ToTable("store_offer_group");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Description)
                    .IsRequired()
                    .HasColumnName("description")
                    .HasColumnType("varchar(500)")
                    .HasDefaultValue("");

                entity.Property(e => e.DisplayFlags)
                    .HasColumnName("displayFlags")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.DisplayInfoOverride)
                    .HasColumnName("displayInfoOverride")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasColumnName("name")
                    .HasColumnType("varchar(50)")
                    .HasDefaultValue("");

                entity.Property(e => e.Visible)
                    .HasColumnName("visible")
                    .HasColumnType("tinyint(1) unsigned")
                    .HasDefaultValue(0);
            });

            modelBuilder.Entity<StoreOfferGroupCategoryModel>(entity =>
            {
                entity.ToTable("store_offer_group_category");

                entity.HasKey(e => new { e.Id, e.CategoryId })
                    .HasName("PRIMARY");

                entity.HasIndex(e => e.CategoryId)
                    .HasDatabaseName("FK__store_offer_group_category_categoryId__store_category_id");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.CategoryId)
                    .HasColumnName("categoryId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Index)
                    .HasColumnName("index")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Visible)
                    .HasColumnName("visible")
                    .HasColumnType("tinyint(1) unsigned")
                    .HasDefaultValue(1);

                entity.HasOne(d => d.Category)
                    .WithMany(p => p.StoreOfferGroupCategory)
                    .HasForeignKey(d => d.CategoryId)
                    .HasConstraintName("FK__store_offer_group_category_categoryId__store_category_id");

                entity.HasOne(d => d.OfferGroup)
                    .WithMany(p => p.StoreOfferGroupCategory)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__store_offer_group_category_id__store_offer_group_id");
            });

            modelBuilder.Entity<StoreOfferItemModel>(entity =>
            {
                entity.ToTable("store_offer_item");

                entity.HasKey(e => new { e.Id, e.GroupId })
                    .HasName("PRIMARY");

                entity.HasIndex(e => e.GroupId)
                    .HasDatabaseName("FK__store_offer_item_groupId__store_offer_group_id");

                entity.HasIndex(e => e.Id)
                    .HasDatabaseName("id")
                    .IsUnique();

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.GroupId)
                    .HasColumnName("groupId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Description)
                    .IsRequired()
                    .HasColumnName("description")
                    .HasColumnType("varchar(500)")
                    .HasDefaultValue("");

                entity.Property(e => e.DisplayFlags)
                    .HasColumnName("displayFlags")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Field6)
                    .HasColumnName("field_6")
                    .HasColumnType("bigint(20)")
                    .HasDefaultValue(0);

                entity.Property(e => e.Field7)
                    .HasColumnName("field_7")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasColumnName("name")
                    .HasColumnType("varchar(50)")
                    .HasDefaultValue("");

                entity.Property(e => e.Visible)
                    .HasColumnName("visible")
                    .HasColumnType("tinyint(1) unsigned")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.Group)
                    .WithMany(p => p.StoreOfferItem)
                    .HasForeignKey(d => d.GroupId)
                    .HasConstraintName("FK__store_offer_item_groupId__store_offer_group_id");
            });

            modelBuilder.Entity<StoreOfferItemDataModel>(entity =>
            {
                entity.ToTable("store_offer_item_data");

                entity.HasKey(e => new { e.Id, e.ItemId })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.ItemId)
                    .HasColumnName("itemId")
                    .HasColumnType("smallint(5) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Amount)
                    .HasColumnName("amount")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(1);

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.OfferItem)
                    .WithMany(p => p.StoreOfferItemData)
                    .HasPrincipalKey(p => p.Id)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__store_offer_item_data_id__store_offer_item_id");
            });

            modelBuilder.Entity<StoreOfferItemPriceModel>(entity =>
            {
                entity.ToTable("store_offer_item_price");

                entity.HasKey(e => new { e.Id, e.CurrencyId })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.CurrencyId)
                    .HasColumnName("currencyId")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.DiscountType)
                    .HasColumnName("discountType")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.DiscountValue)
                    .HasColumnName("discountValue")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.Property(e => e.Expiry)
                    .HasColumnName("expiry")
                    .HasColumnType("bigint(20)")
                    .HasDefaultValue(0);

                entity.Property(e => e.Field14)
                    .HasColumnName("field_14")
                    .HasColumnType("bigint(20)")
                    .HasDefaultValue(0);

                entity.Property(e => e.Price)
                    .HasColumnName("price")
                    .HasColumnType("float")
                    .HasDefaultValue(0);

                entity.HasOne(d => d.OfferItem)
                    .WithMany(p => p.StoreOfferItemPrice)
                    .HasPrincipalKey(p => p.Id)
                    .HasForeignKey(d => d.Id)
                    .HasConstraintName("FK__store_offer_item_price_id__store_offer_item_id");
            });

            modelBuilder.Entity<TriggerVolumeModel>(entity =>
            {
                entity.ToTable("trigger_volume");

                entity.HasKey(e => e.Id)
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned");

                entity.Property(e => e.Description)
                    .HasColumnName("description")
                    .HasColumnType("varchar(512)");
            });

            modelBuilder.Entity<TriggerVolumeBoundModel>(entity =>
            {
                entity.ToTable("trigger_volume_bound");

                entity.HasKey(e => new { e.Id, e.Index })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned");

                entity.Property(e => e.Index)
                    .HasColumnName("index")
                    .HasColumnType("tinyint(3) unsigned");

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .HasColumnType("tinyint(3) unsigned")
                    .HasConversion<EnumToNumberConverter<TriggerVolumeBoundType, byte>>();

                entity.Property(e => e.WorldId)
                    .HasColumnName("worldId")
                    .HasColumnType("smallint(5) unsigned");

                entity.Property(e => e.MinX)
                    .HasColumnName("minX")
                    .HasColumnType("float")
                    .HasDefaultValue(0f);

                entity.Property(e => e.MinY)
                    .HasColumnName("minY")
                    .HasColumnType("float")
                    .HasDefaultValue(0f);

                entity.Property(e => e.MinZ)
                    .HasColumnName("minZ")
                    .HasColumnType("float")
                    .HasDefaultValue(0f);

                entity.Property(e => e.MaxX)
                    .HasColumnName("maxX")
                    .HasColumnType("float")
                    .HasDefaultValue(0f);

                entity.Property(e => e.MaxY)
                    .HasColumnName("maxY")
                    .HasColumnType("float")
                    .HasDefaultValue(0f);

                entity.Property(e => e.MaxZ)
                    .HasColumnName("maxZ")
                    .HasColumnType("float")
                    .HasDefaultValue(0f);

                entity.Property(e => e.Radius)
                    .HasColumnName("radius")
                    .HasColumnType("float")
                    .HasDefaultValue(0f);

                entity.HasOne(b => b.Volume)
                    .WithMany(v => v.Bounds)
                    .HasForeignKey(b => b.Id)
                    .HasConstraintName("FK__trigger_volume_bound_id__trigger_volume_id");
            });

            modelBuilder.Entity<TutorialModel>(entity =>
            {
                entity.ToTable("tutorial");

                entity.HasKey(e => new { e.Id, e.Type, e.TriggerId })
                    .HasName("PRIMARY");

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0)
                    .HasComment("Tutorial ID");

                entity.Property(e => e.Type)
                    .HasColumnName("type")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.TriggerId)
                    .HasColumnName("triggerId")
                    .HasColumnType("int(10) unsigned")
                    .HasDefaultValue(0);

                entity.Property(e => e.Note)
                    .IsRequired()
                    .HasColumnName("note")
                    .HasColumnType("varchar(50)")
                    .HasDefaultValue("");
            });

            modelBuilder.Entity<VersionModel>(entity =>
            {
                entity.ToTable("version");

                entity.HasKey(e => new { e.FileName, e.FileHash })
                    .HasName("PRIMARY");

                entity.Property(e => e.FileName)
                    .HasColumnName("fileName")
                    .IsRequired();

                entity.Property(e => e.FileHash)
                    .HasColumnName("fileHash")
                    .IsRequired();

                entity.Property(e => e.AppliedOn)
                    .HasColumnName("appliedOn");
            });

            modelBuilder.ApplyConfiguration(new ExperienceBaseConfiguration());
            modelBuilder.ApplyConfiguration(new ExperienceDifferentialConfiguration());
        }
    }
}
