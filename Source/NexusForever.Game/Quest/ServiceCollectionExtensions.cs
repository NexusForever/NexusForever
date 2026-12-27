using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Entity;
using NexusForever.Game.Quest.Periodic;
using NexusForever.Shared;

namespace NexusForever.Game.Quest
{
    public static class ServiceCollectionExtensions
    {
        public static void AddGameQuest(this IServiceCollection sc)
        {
            sc.AddGameQuestPeriodic();

            sc.AddSingletonLegacy<IGlobalQuestManager, GlobalQuestManager>();

            sc.AddTransient<IQuestManager, QuestManager>();
            sc.AddTransientFactory<IQuest, Quest>();
        }
    }
}
