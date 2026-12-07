using System.Collections.Generic;
using System.Linq;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Abilities;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Spell
{
    public class ClientRequestActionSetChangesHandler : IMessageHandler<IWorldSession, ClientRequestActionSetChanges>
    {
        public void HandleMessage(IWorldSession session, ClientRequestActionSetChanges requestActionSetChanges)
        {
            // TODO: check for client validity, e.g. Level & Spell4TierRequirements

            IActionSet actionSet = session.Player.SpellManager.GetActionSet(requestActionSetChanges.ActionSetIndex);

            // what the client was last told it had left. The counts belong to the active action
            // set, so a change made to another one leaves them where they are.
            int abilityPointsBefore = session.Player.SpellManager.AbilityPoints;

            List<IActionSetShortcut> shortcuts = actionSet.Actions.ToList();
            for (UILocation i = 0; i < (UILocation)requestActionSetChanges.Actions.Count; i++)
            {
                IActionSetShortcut shortcut = actionSet.GetShortcut(i);
                if (shortcut != null)
                    actionSet.RemoveShortcut(i);

                uint spell4BaseId = requestActionSetChanges.Actions[(int)i];
                if (spell4BaseId != 0u)
                {
                    IActionSetShortcut existingShortcut = shortcuts.SingleOrDefault(s => s.ObjectId == spell4BaseId);
                    byte tier = existingShortcut?.Tier ?? 1;
                    actionSet.AddShortcut(i, ShortcutType.SpellbookItem, spell4BaseId, tier);
                }
            }

            foreach (ClientRequestActionSetChanges.ActionTier actionTier in requestActionSetChanges.ActionTiers)
                session.Player.SpellManager.UpdateSpell(actionTier.Action, actionTier.Tier, requestActionSetChanges.ActionSetIndex);

            // only new AMP can be added with this packet, filter out existing ones
            List<ushort> newAmps = requestActionSetChanges.Amps
                .Except(actionSet.Amps
                    .Select(a => (ushort)a.Entry.Id))
                .ToList();

            // the AMP selection is validated before anything goes out, so a refused one is never
            // answered with Result Ok. The reply below is the same ServerActionSet either way,
            // carrying the spec's full slot list, and only its Result differs.
            LimitedActionSetResult result = LimitedActionSetResult.Ok;
            if (newAmps.Count > 0)
                result = session.Player.SpellManager.ValidateAmps(requestActionSetChanges.ActionSetIndex, newAmps);

            bool ampsAccepted = newAmps.Count > 0 && result == LimitedActionSetResult.Ok;
            if (ampsAccepted)
            {
                foreach (ushort id in newAmps)
                    actionSet.AddAmp(id);
            }

            session.EnqueueMessageEncrypted(actionSet.BuildServerActionSet(result));

            // the counts only go out when the commit moved them: the client keeps the balance it
            // staged until it is given another, and a commit that changes no tier changes neither
            // count. A tier raised and another lowered to the same total is the same case.
            if (session.Player.SpellManager.AbilityPoints != abilityPointsBefore)
                session.Player.SpellManager.SendServerAbilityPoints();

            if (ampsAccepted)
            {
                session.EnqueueMessageEncrypted(actionSet.BuildServerAmpList());

                // after the whole new selection is in place, so a SpellLevel row gated behind one
                // of these AMPs sees it, and after the AMP list rather than before it
                session.Player.SpellManager.RefreshGatedSpells();
            }
        }
    }
}
