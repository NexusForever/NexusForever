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

            sc.AddTransient<IDelayedSpellExecutorContext, DelayedSpellExecutorContext>();
            sc.AddTransient<IDelayedSpellExecutor, DelayedSpellExecutor>();

            sc.AddTransient<IStandardSpellExecutorContext, StandardSpellExecutorContext>();
            sc.AddTransient<IStandardSpellExecutor, StandardSpellExecutor>();

            sc.AddTransientFactory<ISpellEffectExecutorContext, SpellEffectExecutorContext>();
        }
    }
}
