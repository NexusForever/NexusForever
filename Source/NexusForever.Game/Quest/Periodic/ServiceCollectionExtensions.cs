using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Quest.Periodic;
using NexusForever.Shared;

namespace NexusForever.Game.Quest.Periodic
{
    public static class ServiceCollectionExtensions
    {
        public static void AddGameQuestPeriodic(this IServiceCollection sc)
        {
            sc.AddSingleton<IPeriodicQuestManager, PeriodicQuestManager>();
            sc.AddSingleton<IPeriodicQuestPoolManager, PeriodicQuestPoolManager>();

            sc.AddTransientFactory<IPeriodicQuestRotation, PeriodicQuestRotation>();
            sc.AddTransientFactory<IPeriodicQuestRotationGroup, PeriodicQuestRotationGroup>();
        }
    }
}
