using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Entity.Taxi
{
    public interface ITaxiManager : IDatabaseCharacter, IUpdate
    {
        /// <summary>
        ///  a new <see cref="ITaxiManager"/> from existing <see cref="CharacterModel"/> database model.
        /// </summary>
        void Initialise(IPlayer owner, CharacterModel model);

        /// <summary>
        /// Send the discovered taxi nodes to the client.
        /// </summary>
        void SendInitialPackets();

        /// <summary>
        /// Add tracked <see cref="IWorldEntity"/> that is in vision range of owner <see cref="IPlayer"/>.
        /// </summary>
        void AddVisible(IWorldEntity kiosk);

        /// <summary>
        /// Remove tracked <see cref="IWorldEntity"/> that is no longer in vision range of owner <see cref="IPlayer"/>.
        /// </summary>
        void RemoveVisible(IWorldEntity kiosk);

        /// <summary>
        /// Invoked when owner <see cref="IPlayer"/> is removed from an existing map.
        /// </summary>
        void OnRemoveFromMap();

        /// <summary>
        /// Discover the supplied taxi node, the taxi map offers routes through it from now on.
        /// </summary>
        void DiscoverTaxiNode(IWorldEntity kiosk);

        /// <summary>
        /// Validate the entire flight for the owner <see cref="IPlayer"/>.
        /// </summary>
        bool CanFly(ITaxiFlightPath flightPath);
    }
}
