using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Execute
{
    public static class ServiceCollectionExtensions
    {
        public static void AddGameSpellExecute(this IServiceCollection sc)
        {
            sc.AddSingleton<ISpellExecutorFactory, SpellExecutorFactory>();

            sc.AddTransient<IScheduledSpellExecutorContext, ScheduledSpellExecutorContext>();
            sc.AddTransient<IScheduledSpellExecutor, ScheduledSpellExecutor>();

            sc.AddTransient<IStandardSpellExecutorContext, StandardSpellExecutorContext>();
            sc.AddTransient<IStandardSpellExecutor, StandardSpellExecutor>();

            sc.AddTransient<IAuraSpellExecutorContext, AuraSpellExecutorContext>();
            sc.AddTransient<IAuraSpellExecutor, AuraSpellExecutor>();

            sc.AddTransientFactory<ISpellEffectExecutorContext, SpellEffectExecutorContext>();
        }
    }
}
