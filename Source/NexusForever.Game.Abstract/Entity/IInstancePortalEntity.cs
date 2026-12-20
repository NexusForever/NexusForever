using NexusForever.Game.Abstract.Map.Instance;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IInstancePortalEntity : IUnitEntity
    {
        IInstancePortal InstancePortal { get; }
    }
}
