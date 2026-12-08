using System.Collections.Generic;
using System.Linq;
using NexusForever.Game.Abstract.Entity;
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

            // the tier every ability of the action set stands at before any slot is touched, taken
            // by value: a shortcut emptied by one slot of the walk below is reused by the next one
            // to fill it, so a tier read off a shortcut afterwards may belong to another ability
            Dictionary<uint, byte> tiers = SlottedTiers(actionSet);

            for (UILocation i = 0; i < (UILocation)requestActionSetChanges.Actions.Count; i++)
            {
                IActionSetShortcut shortcut = actionSet.GetShortcut(i);
                if (shortcut != null)
                    actionSet.RemoveShortcut(i);

                uint spell4BaseId = requestActionSetChanges.Actions[(int)i];
                if (spell4BaseId != 0u)
                {
                    byte tier = SlottedTier(session.Player.SpellManager, tiers, spell4BaseId);
                    actionSet.AddShortcut(i, ShortcutType.SpellbookItem, spell4BaseId, tier);
                }
            }

            GiveUpTiersOfRemoved(session.Player.SpellManager, actionSet, tiers,
                requestActionSetChanges.ActionTiers.Select(t => t.Action).ToHashSet());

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

        /// <summary>
        /// The tier every <see cref="ShortcutType.SpellbookItem"/> ability of supplied
        /// <see cref="IActionSet"/> stands at, by base spell id.
        /// </summary>
        /// <remarks>
        /// The same ability in two slots is not something the action set should hold; the higher of
        /// the two tiers is taken so that a request cannot decide which one counts.
        /// </remarks>
        private static Dictionary<uint, byte> SlottedTiers(IActionSet actionSet)
        {
            var tiers = new Dictionary<uint, byte>();

            foreach (IActionSetShortcut shortcut in actionSet.Actions)
            {
                if (shortcut.ShortcutType != ShortcutType.SpellbookItem)
                    continue;

                if (!tiers.TryGetValue(shortcut.ObjectId, out byte tier) || shortcut.Tier > tier)
                    tiers[shortcut.ObjectId] = shortcut.Tier;
            }

            return tiers;
        }

        /// <summary>
        /// The tier an ability takes its slot at: the one it already stood at in this action set,
        /// else the character wide one.
        /// </summary>
        /// <remarks>
        /// An ability that was not in the action set has no tier of its own there, and the character
        /// wide tier is where a tier kept for an unslotted ability lives, so it is what an ability
        /// coming back onto the bar starts from. For one that paid for its tier that is 1, because
        /// the tier was given up when it left the bar.
        /// </remarks>
        private static byte SlottedTier(ISpellManager spellManager, Dictionary<uint, byte> tiers,
            uint spell4BaseId)
        {
            if (tiers.TryGetValue(spell4BaseId, out byte tier))
                return tier;

            byte characterTier = spellManager.GetSpell(spell4BaseId)?.Tier ?? 1;
            return characterTier < 1 ? (byte)1 : characterTier;
        }

        /// <summary>
        /// Give up the tier of every ability supplied request takes out of the action set.
        /// </summary>
        /// <remarks>
        /// An ability named by a tier entry is left out: the entry is applied afterwards and answers
        /// for the ability itself, so the client is told its tier once either way. An ability that
        /// only moved from one slot to another keeps its tier, having not left the action set.
        /// </remarks>
        private static void GiveUpTiersOfRemoved(ISpellManager spellManager, IActionSet actionSet,
            Dictionary<uint, byte> tiers, HashSet<uint> named)
        {
            foreach ((uint spell4BaseId, byte tier) in tiers)
            {
                if (tier < 2 || named.Contains(spell4BaseId))
                    continue;

                if (actionSet.GetShortcut(ShortcutType.SpellbookItem, spell4BaseId) != null)
                    continue;

                spellManager.ResetTier(spell4BaseId, actionSet.Index, tier);
            }
        }
    }
}
