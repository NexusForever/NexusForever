using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Map.Lock;
using NexusForever.Game.Static.Setting;

namespace NexusForever.Game.Map.Lock
{
    public class ContentMapLock : MapLock, IContentMapLock
    {
        public WorldDifficulty Difficulty { get; private set; }
        public byte? PrimeLevel { get; private set; }
        public byte? ScalingLevel { get; private set; }

        #region Dependency Injection

        public ContentMapLock(
            ILogger<MapLock> log)
            : base(log)
        {
        }

        #endregion

        public void Initialise(WorldDifficulty difficulty, byte? primeLevel, byte? scalingLevel)
        {
            Difficulty   = difficulty;
            PrimeLevel   = primeLevel;
            ScalingLevel = scalingLevel;
        }
    }
}
