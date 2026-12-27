using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Volume;
using NexusForever.Shared;

namespace NexusForever.Game.Volume
{
    public static class ServiceCollectionExtensions
    {
        public static void AddGameVolume(this IServiceCollection sc)
        {
            sc.AddSingleton<ITriggerVolumeManager, TriggerVolumeManager>();
            sc.AddTransientFactory<ITriggerVolume, TriggerVolume>();
            sc.AddTransientFactory<ITriggerVolumeBound, TriggerVolumeBound>();

            sc.AddSingleton<ITriggerVolumeWorldManager, TriggerVolumeWorldManager>();
            sc.AddTransientFactory<ITriggerVolumeBoundWorld, TriggerVolumeBoundWorld>();
            sc.AddTransientFactory<ITriggerVolumeBoundCell, TriggerVolumeBoundCell>();
        }
    }
}
