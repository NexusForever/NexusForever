using NexusForever.Game.Abstract.Map.Instance;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IInstancePortalEntity : IUnitEntity
    {
        IInstancePortal InstancePortal { get; }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> enters trigger volume for <see cref="IInstancePortalEntity"/>.
        /// </summary>
        void OnEnterTriggerVolume(IPlayer activator);
    }
}
