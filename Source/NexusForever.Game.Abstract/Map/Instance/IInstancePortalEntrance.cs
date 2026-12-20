using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Matching;
using NexusForever.Game.Static.Setting;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract.Map.Instance
{
    public interface IInstancePortalEntrance : IInstancePortal
    {
        WorldEntry WorldEntry { get; }
        InstanceParameterFlags Parameters { get; }
        IMapEntrance MapEntrance { get; }

        /// <summary>
        /// Initialise instance portal entrance supplied with <see cref="GameTable.Model.WorldEntry"/>.
        /// </summary>
        void Initialise(WorldEntry entry);

        /// <summary>
        /// Return <see cref="WorldDifficultyFlags"/> the <see cref="IPlayer"/> can use at this instance portal entrance.
        /// </summary>
        WorldDifficultyFlags GetDifficulty(IPlayer player);

        byte GetMaxPrimeLevel(IPlayer player);

        /// <summary>
        /// Return if prime is allowed to be used at this instance portal entrance.
        /// </summary>
        bool IsPrimeAllowed(byte level);
    }
}
