using System.Collections.Generic;
using System.Linq;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Abilities;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Spell
{
    /// <summary>
    /// Commit the AMP selection of the active action set.
    /// </summary>
    /// <remarks>
    /// The message carries an AMP list for the active action set and no spec index of its own. This
    /// handler is additive: it selects the listed AMPs that are not selected yet, ignoring ids that
    /// already are, and removes nothing — an AMP is given up through the respec message instead. An
    /// empty list therefore changes nothing. The other path that can change the selection is
    /// <see cref="ClientRequestActionSetChanges"/>, which carries the AMP list alongside the
    /// shortcuts and the tiers; this handler shares its validation, so a selection refused here is
    /// refused there in the same way and answered with the same reply, and nothing is changed until
    /// the whole list has passed. The shipped client's ability trainer window can send this message
    /// with an empty list, but with the shipped tables the client refuses that call locally before
    /// it reaches the wire.
    /// </remarks>
    public class ClientCommitAmpSpecHandler : IMessageHandler<IWorldSession, ClientCommitAmpSpec>
    {
        public void HandleMessage(IWorldSession session, ClientCommitAmpSpec clientCommitAmpSpec)
        {
            byte specIndex = session.Player.SpellManager.ActiveActionSet;

            IActionSet actionSet = session.Player.SpellManager.GetActionSet(specIndex);

            // the client sends the active spec's existing selection together with the pending additions,
            // so only the ids that are not selected yet are new; an id already selected is left alone
            // and a repeated id counts once.
            List<ushort> newAmps = clientCommitAmpSpec.Amps
                .Where(id => actionSet.GetAmp(id) == null)
                .Distinct()
                .ToList();

            if (newAmps.Count > 0)
            {
                LimitedActionSetResult result = session.Player.SpellManager.ValidateAmps(specIndex, newAmps);
                if (result != LimitedActionSetResult.Ok)
                {
                    // the refusal ClientRequestActionSetChanges answers with: the action set carrying
                    // the result code, which leaves the client's view of the spec correct and does not
                    // let a rejected selection look committed.
                    session.EnqueueMessageEncrypted(actionSet.BuildServerActionSet(result));
                    return;
                }

                foreach (ushort id in newAmps)
                    actionSet.AddAmp(id);
            }

            session.EnqueueMessageEncrypted(actionSet.BuildServerAmpList());

            if (newAmps.Count > 0)
            {
                // after the whole new selection is in place, so a SpellLevel row gated behind one of
                // these AMPs sees it, and after the AMP list rather than before it
                session.Player.SpellManager.RefreshGatedSpells();
            }
        }
    }
}
