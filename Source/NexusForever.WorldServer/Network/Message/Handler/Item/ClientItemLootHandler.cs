using System;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Item;

namespace NexusForever.WorldServer.Network.Message.Handler.Item
{
    public class ClientItemLootHandler : IMessageHandler<IWorldSession, ClientItemLoot>
    {
        public void HandleMessage(IWorldSession session, ClientItemLoot useLootBag)
        {
            IItem item = session.Player.Inventory.GetItem(useLootBag.From);
            if (item == null)
                throw new ArgumentException($"Item missing at Inventory Location {useLootBag.From.Location} and Index {useLootBag.From.BagIndex}.");

            if (useLootBag.ItemGuid != item.Guid)
                throw new InvalidOperationException($"Guid {useLootBag.ItemGuid} received does not match the Item found at Inventory Location {useLootBag.From.Location} and Index {useLootBag.From.BagIndex}.");

            // TODO: understand the logic the client uses to determine what items can be used
            /*if (item.Info.Entry.Item2CategoryId != 138)
                throw new NotImplementedException();*/

            if (session.Player.Inventory.ItemUse(item))
                session.Player.Map.LootManager.GenerateLoot(session.Player, item);
        }
    }
}
