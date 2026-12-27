namespace NexusForever.Game.Abstract.Entity
{
    public interface IPlugEntity : IWorldEntity
    {
        ushort PlugId { get; }

        void Initialise(ushort socketId, ushort plugId);
    }
}
