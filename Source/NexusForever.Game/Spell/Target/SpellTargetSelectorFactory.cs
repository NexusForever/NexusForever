using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Spell.Target;

namespace NexusForever.Game.Spell.Target
{
    public class SpellTargetSelectorFactory : ISpellTargetSelectorFactory
    {
        #region Dependency Injection

        private readonly IServiceProvider serviceProvider;

        public SpellTargetSelectorFactory(
            IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        #endregion

        public T GetSpellTargetSelectorContext<T>() where T : ISpellTargetSelectorContext
        {
            return serviceProvider.GetService<T>();
        }

        public T GetSpellTargetSelector<T>() where T : ISpellTargetSelector
        {
            return serviceProvider.GetService<T>();
        }
    }
}
