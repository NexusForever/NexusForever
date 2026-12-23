using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using NexusForever.Game.Abstract.Volume;

namespace NexusForever.WorldServer.Service
{
    public class TriggerVolumeHostedService : IHostedService
    {
        #region Dependency Injection

        private readonly ITriggerVolumeManager triggerVolumeManager;
        private readonly ITriggerVolumeWorldManager triggerVolumeWorldManager;

        public TriggerVolumeHostedService(
            ITriggerVolumeManager triggerVolumeManager,
            ITriggerVolumeWorldManager triggerVolumeWorldManager)
        {
            this.triggerVolumeManager      = triggerVolumeManager;
            this.triggerVolumeWorldManager = triggerVolumeWorldManager;
        }

        #endregion

        public Task StartAsync(CancellationToken cancellationToken)
        {
            triggerVolumeManager.Initialise();
            triggerVolumeWorldManager.Initialise();

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
