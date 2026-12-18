using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Spell.Execute;

namespace NexusForever.Game.Spell.Execute
{
    public class SpellExecutorFactory : ISpellExecutorFactory
    {
        #region Dependency Injection

        private readonly IServiceProvider serviceProvider;

        public SpellExecutorFactory(
            IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        #endregion

        public T GetSpellExecutor<T>() where T : ISpellExecutor
        {
            return serviceProvider.GetService<T>();
        }

        public T GetSpellExecutorContext<T>() where T : ISpellExecutorContext
        {
            return serviceProvider.GetService<T>();
        }
    }
}
