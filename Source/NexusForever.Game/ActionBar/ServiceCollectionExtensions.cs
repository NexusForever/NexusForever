using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.ActionBar;
using NexusForever.Shared;

namespace NexusForever.Game.ActionBar
{
    public static class ServiceCollectionExtensions
    {
        public static void AddGameActionBar(this IServiceCollection sc)
        {
            sc.AddTransient<IActionBarManager, ActionBarManager>();
            sc.AddTransientFactory<IActionBar, ActionBar>();
        }
    }
}
