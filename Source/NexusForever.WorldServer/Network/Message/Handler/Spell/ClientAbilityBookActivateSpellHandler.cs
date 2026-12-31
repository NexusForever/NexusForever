using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Abilities;

namespace NexusForever.WorldServer.Network.Message.Handler.Spell
{
    /// <summary>
    /// Discontinued as abilities are no longer unlocked through a trainer but through levels
    /// Implemented as a stub that does nothing on the server.
    /// Buys the first tier of an ability at an ability trainer.
    /// </summary>
    /// <remarks>
    /// The message names one ability and whether it is to be activated, and in the shipped client
    /// it is what the ability trainer window sends to buy the ability's first tier for the base
    /// spell's training cost. That cost model is superseded here by the level unlock gate:
    /// abilities are granted as the character reaches the level that grants them and nothing is
    /// paid for a first tier, so there is nothing for this message to buy and nothing to charge.
    ///
    /// It is therefore handled and changes nothing: no ability is granted or taken away, no
    /// currency moves, no tier is written and nothing is sent back. The handler exists so the
    /// message is read off the wire and accounted for rather than logged as unhandled.
    /// </remarks>
    public class ClientAbilityBookActivateSpellHandler : IMessageHandler<IWorldSession, ClientAbilityBookActivateSpell>
    {
        public void HandleMessage(IWorldSession session, ClientAbilityBookActivateSpell clientAbilityBookActivateSpell)
        {
        }
    }
}
