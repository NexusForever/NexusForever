using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Spell;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Spell
{
    /// <summary>
    /// Answer a refused change to a character's action sets.
    /// </summary>
    internal static class ActionSetRefusal
    {
        /// <summary>
        /// Tell the client supplied change to its action sets was refused with supplied
        /// <see cref="LimitedActionSetResult"/>.
        /// </summary>
        /// <remarks>
        /// One action set per spec, each carrying that spec's slots as the server holds them now
        /// and the result code, and nothing else: no cache clear, no tier message, no ability point
        /// counts, no AMP list. A refusal changes nothing, so every figure the client could be
        /// shown is the one it already had, and the four action sets are what put its staged view
        /// of the spec it was editing back to the server's.
        /// </remarks>
        public static void Send(IWorldSession session, LimitedActionSetResult result)
        {
            for (byte i = 0; i < ActionSet.MaxActionSets; i++)
            {
                IActionSet actionSet = session.Player.SpellManager.GetActionSet(i);
                session.EnqueueMessageEncrypted(actionSet.BuildServerActionSet(result));
            }
        }
    }
}
