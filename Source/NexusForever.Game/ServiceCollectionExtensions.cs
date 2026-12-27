using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Addon;
using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Achievement;
using NexusForever.Game.ActionBar;
using NexusForever.Game.Addon;
using NexusForever.Game.Character;
using NexusForever.Game.Chat;
using NexusForever.Game.Cinematic;
using NexusForever.Game.Combat;
using NexusForever.Game.Customisation;
using NexusForever.Game.Entity;
using NexusForever.Game.Group;
using NexusForever.Game.Guild;
using NexusForever.Game.Housing;
using NexusForever.Game.Loot;
using NexusForever.Game.Map;
using NexusForever.Game.Matching;
using NexusForever.Game.Prerequisite;
using NexusForever.Game.PublicEvent;
using NexusForever.Game.Quest;
using NexusForever.Game.RBAC;
using NexusForever.Game.Reputation;
using NexusForever.Game.Server;
using NexusForever.Game.Spell;
using NexusForever.Game.Storefront;
using NexusForever.Game.Story;
using NexusForever.Game.Volume;
using NexusForever.Shared;

namespace NexusForever.Game
{
    public static class ServiceCollectionExtensions
    {
        public static void AddGame(this IServiceCollection sc)
        {
            sc.AddSingletonLegacy<IAssetManager, AssetManager>();
            sc.AddSingletonLegacy<ICleanupManager, CleanupManager>();
            sc.AddSingletonLegacy<IDisableManager, DisableManager>();
            sc.AddSingletonLegacy<IItemManager, ItemManager>();
            sc.AddSingletonLegacy<IRealmContext, RealmContext>();
            sc.AddSingletonLegacy<IShutdownManager, ShutdownManager>();
            sc.AddSingletonLegacy<IDamageCalculator, DamageCalculator>();

            sc.AddTransient<IRapidTransportCostCalculator, RapidTransportCostCalculator>();

            sc.AddSingleton<INexusForeverAddonMessageManager, NexusForeverAddonMessageManager>();

            sc.AddGameAchievement();
            sc.AddGameActionBar();
            sc.AddGameCharacter();
            sc.AddGameCinematic();
            sc.AddGameCombat();
            sc.AddGameCustomisation();
            sc.AddGameEntity();
            sc.AddGameEvent();
            sc.AddGameGroup();
            sc.AddGameGuild();
            sc.AddGameHousing();
            sc.AddGameLoot();
            sc.AddGameMap();
            sc.AddGameMatching();
            sc.AddGamePrerequisite();
            sc.AddGameQuest();
            sc.AddGameRbac();
            sc.AddGameReputation();
            sc.AddGameServer();
            sc.AddGameChat();
            sc.AddGameSpell();
            sc.AddGameStore();
            sc.AddGameStory();
            sc.AddGameVolume();
        }
    }
}
