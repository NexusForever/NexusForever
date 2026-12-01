using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Entity.Movement;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Model;

namespace NexusForever.Game.Entity
{
    public class PlugEntity : WorldEntity, IPlugEntity
    {
        public override EntityType Type => EntityType.Plug;

        public ushort SocketId { get; set; }
        public ushort PlugId { get; set; }

        #region Dependency Injection

        public PlugEntity(
            IMovementManager movementManager,
            IEntitySummonFactory entitySummonFactory)
            : base(movementManager, entitySummonFactory)
        {
        }

        #endregion

        public void Initialise(ushort socketId, ushort plugId)
        {
            SocketId = socketId;
            PlugId = plugId;
        }

        /// <summary>
        /// Initialise <see cref="IWorldEntity"/> from an existing database model.
        /// </summary>
        public override void Initialise(ICreatureInfo creatureInfo, EntityModel model)
        {
            base.Initialise(creatureInfo, model);

            SocketId = model.WorldSocketId;
            PlugId = model.PlugId.Value;
        }

        protected override IEntityModel BuildEntityModel()
        {
            return new PlugModel
            {
                SocketId  = SocketId,
                PlugId    = PlugId,
                PlugFlags = 63
            };
        }
    }
}
