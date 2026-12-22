using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.WorldServer.Network.Message.Handler.Item
{
    public class ClientItemUseHandler : IMessageHandler<IWorldSession, ClientItemUse>
    {
        public void HandleMessage(IWorldSession session, ClientItemUse itemUse)
        {
            // Before it sent this message the client created a pending cast of its own and stamped it
            // with itemUse.CastingId. It has no timeout for one, so every refusal below has to answer
            // that id or the ability stays greyed out by the predicted cooldown for the rest of the
            // session. A refusal that carries no spell id still clears the pending cast and releases
            // the cooldown, but shows the player no text.
            IItem item = session.Player.Inventory.GetItem(itemUse.Location);
            if (item == null)
            {
                // An honest client reaches this: a double click, or a use of an item that another path
                // moved or consumed between the click and this message. InvalidPacketValueException
                // force-disconnects the session, which is the wrong answer to a race.
                session.Player.SendSpellCastResult(itemUse.ClientSpellCastUniqueId, 0, CastResult.ItemUnknown);
                return;
            }

            if (item.Info.SpecialEntry == null)
            {
                // Also honest-client reachable: any item whose ItemSpecialId00 is 0 or names a row this
                // server's tables do not have. The client cannot tell a usable item from an unusable one.
                session.Player.SendSpellCastResult(itemUse.ClientSpellCastUniqueId, 0, CastResult.ItemBad);
                return;
            }

            if (item.Info.SpecialEntry.Spell4IdOnActivate == 0)
            {
                session.Player.SendSpellCastResult(itemUse.ClientSpellCastUniqueId, 0, CastResult.ItemNoSpellId);
                return;
            }

            session.Player.CastSpell(item.Info.SpecialEntry.Spell4IdOnActivate, new SpellParameters
            {
                PrimaryTargetId         = itemUse.TargetUnitId,
                TargetPosition          = itemUse.Position,
                ClientSpellCastUniqueId = itemUse.ClientSpellCastUniqueId,
                ConsumeItemGuid         = item.Guid,
                ItemInfo                = item.Info
            });
        }
    }
}
