using NexusForever.Game.Static.Setting;

namespace NexusForever.Game.Abstract.Map.Lock
{
    public interface IContentMapLock : IMapLock
    {
        WorldDifficulty Difficulty { get; }
        byte? PrimeLevel { get; }
        byte? ScalingLevel { get; }

        void Initialise(WorldDifficulty difficulty, byte? primeLevel, byte? scalingLevel);
    }
}
