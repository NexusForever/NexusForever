using NexusForever.Game.Abstract.Matching.Match;
using NexusForever.Game.Static.Setting;

namespace NexusForever.Game.Abstract.Map.Instance
{
    public interface IContentMapInstance : IMapInstance
    {
        WorldDifficulty Difficulty { get; }
        byte? PrimeLevel { get; }
        byte? ScalingLevel { get; }

        /// <summary>
        /// Active <see cref="IMatch"/> for map.
        /// </summary>
        IMatch Match { get; }

        /// <summary>
        /// Add <see cref="IMatch"/> for map.
        /// </summary>
        void SetMatch(IMatch match);

        void SetDifficulty(WorldDifficulty difficulty);

        void SetPrimeLevel(byte level);

        void SetScalingLevel(byte level);

        /// <summary>
        /// Remove <see cref="IMatch"/> for map.
        /// </summary>
        void RemoveMatch();

        /// <summary>
        /// Invoked when the <see cref="IMatch"/> for the map finishes.
        /// </summary>
        void OnMatchFinish();
    }
}
