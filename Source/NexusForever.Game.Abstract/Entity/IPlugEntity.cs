namespace NexusForever.Game.Abstract.Entity
{
    public interface IPlugEntity : IWorldEntity
    {
        ushort SocketId { get; }
        ushort PlugId { get; }

        void Initialise(ushort socketId, ushort plugId);
    }
}
