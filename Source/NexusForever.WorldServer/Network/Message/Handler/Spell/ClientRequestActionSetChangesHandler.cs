using System.Collections.Generic;
using System.Linq;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Abilities;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Spell
{
    public class ClientRequestActionSetChangesHandler : IMessageHandler<IWorldSession, ClientRequestActionSetChanges>
    {
        #region Dependency Injection

        private readonly ISpellInfoManager spellInfoManager;
        private readonly IGameTableManager gameTableManager;

        public ClientRequestActionSetChangesHandler(
            ISpellInfoManager spellInfoManager,
            IGameTableManager gameTableManager)
        {
            this.spellInfoManager = spellInfoManager;
            this.gameTableManager = gameTableManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientRequestActionSetChanges requestActionSetChanges)
        {
            // Atomic handling of this message is necessary to leave the action set in a consistent state,
            // so the whole request is worked out and judged against the state as it stands.

            // There is a refusal for a commit (Code 38) that arrives while an earlier one from the same
            // client is still being answered, and nothing here can meet it: a commit is handled to
            // completion before the next message of that session is read, so a commit of this
            // session is never in flight while this runs and the case cannot arise.

            ISpellManager spellManager = session.Player.SpellManager;

            byte specIndex = requestActionSetChanges.ActionSetIndex;

            // the commit edits the spec the character is in rather than whichever one it names, so
            // an index that is not the active one is refused; that covers an index outside the
            // action sets, which is why nothing below has to range check it
            if (specIndex != spellManager.ActiveActionSet)
            {
                ActionSetRefusal.Send(session, LimitedActionSetResult.InvalidSpecIndex);
                return;
            }

            IActionSet actionSet = spellManager.GetActionSet(specIndex);

            // the tier every ability of the action set stands at before any slot is touched, taken
            // by value: a shortcut emptied by one slot of the walk below is reused by the next one
            // to fill it, so a tier read off a shortcut afterwards may belong to another ability
            Dictionary<uint, byte> tiers = SlottedTiers(actionSet);

            // only new AMP can be added with this packet, filter out existing ones
            List<ushort> newAmps = requestActionSetChanges.Amps
                .Except(actionSet.Amps.Select(a => (ushort)a.Entry.Id))
                .ToList();

            // the whole request is worked out and judged against the state as it stands, before
            // anything is touched, so a refused commit leaves every slot, tier, AMP and count
            // exactly where it was and the client's own view of the spec is what the refusal puts
            // back. Everything below this point changes something
            LimitedActionSetResult result = Plan(session.Player, actionSet, requestActionSetChanges,
                tiers, newAmps);

            if (result != LimitedActionSetResult.Ok)
            {
                ActionSetRefusal.Send(session, result);
                return;
            }

            // what the client was last told it had left. The counts belong to the active action
            // set, so a change made to another one leaves them where they are.
            int abilityPointsBefore = spellManager.AbilityPoints;

            // an accepted commit is answered in a fixed order: the cast of the action set update
            // spell, the clear, then the tier changes as they are applied below, then the counts if
            // they moved, then the action set itself and last the AMP list when the selection changed
            CastActionSetUpdateSpell(session.Player);
            session.EnqueueMessageEncrypted(new ServerActionSetClearCache());

            for (UILocation i = 0; i < (UILocation)requestActionSetChanges.Actions.Count; i++)
            {
                IActionSetShortcut shortcut = actionSet.GetShortcut(i);
                if (shortcut != null)
                    actionSet.RemoveShortcut(i);

                uint spell4BaseId = requestActionSetChanges.Actions[(int)i];
                if (spell4BaseId != 0u)
                {
                    byte tier = SlottedTier(spellManager, tiers, spell4BaseId);
                    actionSet.AddShortcut(i, ShortcutType.SpellbookItem, spell4BaseId, tier);
                }
            }

            GiveUpTiersOfRemoved(spellManager, actionSet, tiers,
                requestActionSetChanges.ActionTiers.Select(t => t.Action).ToHashSet());

            foreach (ClientRequestActionSetChanges.ActionTier actionTier in requestActionSetChanges.ActionTiers)
                spellManager.UpdateSpell(actionTier.Action, actionTier.Tier, requestActionSetChanges.ActionSetIndex);

            bool ampsAccepted = newAmps.Count > 0;
            if (ampsAccepted)
            {
                foreach (ushort id in newAmps)
                    actionSet.AddAmp(id);
            }

            // the counts only go out when the commit moved them: the client keeps the balance it
            // staged until it is given another, and a commit that changes no tier changes neither
            // count. A tier raised and another lowered to the same total is the same case.
            if (spellManager.AbilityPoints != abilityPointsBefore)
                spellManager.SendServerAbilityPoints();

            session.EnqueueMessageEncrypted(actionSet.BuildServerActionSet(LimitedActionSetResult.Ok));

            if (ampsAccepted)
            {
                session.EnqueueMessageEncrypted(actionSet.BuildServerAmpList());

                // after the whole new selection is in place, so a SpellLevel row gated behind one
                // of these AMPs sees it, and after the AMP list rather than before it
                spellManager.RefreshGatedSpells();
            }
        }

        /// <summary>
        /// Return the <see cref="LimitedActionSetResult"/> supplied request earns against supplied
        /// <see cref="IActionSet"/>, changing nothing.
        /// </summary>
        /// <remarks>
        /// Every check a commit can fail is made here, over the slots, tiers and AMP selection the
        /// request would leave behind rather than over the ones it names, so a request is judged as
        /// a whole and either applied as a whole or refused without having touched anything. The
        /// slots and the tiers an accepted request results in are worked out again as it is
        /// applied; what is computed here beyond the result code is only what no part of applying
        /// it produces, which is the resulting ability point spend.
        /// </remarks>
        private LimitedActionSetResult Plan(IPlayer player, IActionSet actionSet,
            ClientRequestActionSetChanges request, Dictionary<uint, byte> tiers, List<ushort> newAmps)
        {
            // TODO: beyond the two BadSpellInActionSet cases below a slot's content is not judged -
            // a class ability the character does not own, its unlock level, its tag, and the PvP
            // and dead cases all have result codes of their own and are let through

            // the action bar is fixed in combat, its slots and its tiers alike
            if (player.InCombat)
                return LimitedActionSetResult.InCombat;

            ISpellManager spellManager = player.SpellManager;
            byte specIndex = actionSet.Index;

            // the ability of each of the action set's slots afterwards: the walk empties every slot
            // the request names and fills the ones it names an ability for, leaving the rest alone
            var slots = new Dictionary<UILocation, uint>();
            foreach (IActionSetShortcut shortcut in actionSet.Actions)
            {
                if (shortcut.ShortcutType == ShortcutType.SpellbookItem)
                    slots[shortcut.Location] = shortcut.ObjectId;
            }

            // the abilities the request puts into a slot that did not already hold them
            var added = new List<uint>();

            for (UILocation i = 0; i < (UILocation)request.Actions.Count; i++)
            {
                slots.TryGetValue(i, out uint before);
                slots.Remove(i);

                uint spell4BaseId = request.Actions[(int)i];
                if (spell4BaseId != 0u)
                {
                    slots[i] = spell4BaseId;
                    if (spell4BaseId != before)
                        added.Add(spell4BaseId);
                }
            }

            // an ability in two slots is not something the action set can hold: it is read by
            // ability as well as by slot, and a second slot for one makes the tier it stands at and
            // the points it accounts for questions with two answers
            if (slots.Values.Distinct().Count() != slots.Count)
                return LimitedActionSetResult.DuplicateSpell;

            // only a newly slotted ability is judged here, so a bar that already holds one keeps
            // it. A prerequisite gated ability (an AMP grant) cannot go onto the bar of a spec whose
            // gate is not met, the state the client was last told, not the AMP selection this
            // request adds. A path ability cannot go on while this spec has it at tier 0, which
            // includes one the character does not have at all
            foreach (uint spell4BaseId in added)
            {
                if (!spellManager.IsAbilityUnlocked(spell4BaseId, specIndex))
                    return LimitedActionSetResult.BadSpellInActionSet;

                if (IsPathAbility(spell4BaseId) && spellManager.GetEffectiveTier(spell4BaseId, specIndex) == 0)
                    return LimitedActionSetResult.BadSpellInActionSet;
            }

            // the tier each ability is asked for, the last of two entries naming one ability
            // winning as it does when the entries are applied in order
            var requested = new Dictionary<uint, byte>();
            foreach (ClientRequestActionSetChanges.ActionTier actionTier in request.ActionTiers)
                requested[actionTier.Action] = actionTier.Tier;

            // a tier entry is not restricted to the abilities the action set has a slot for, so
            // every one of them is checked whether or not its tier can be kept
            foreach ((uint spell4BaseId, byte tier) in requested)
            {
                ISpellBaseInfo baseInfo = spellInfoManager.GetSpellBaseInfo(spell4BaseId);
                if (baseInfo == null || spellManager.GetSpell(spell4BaseId) == null)
                    return LimitedActionSetResult.UnknownSpellId;

                // the wire carries the tier in eight bits where the ability has at most nine of
                // them, and a base spell can carry fewer rows than that or be missing the row of a
                // tier inside its own count
                if (tier < 1 || tier > ActionSet.MaxTier || tier > baseInfo.TierCount
                    || baseInfo.GetSpellInfo(tier) == null)
                {
                    return LimitedActionSetResult.InvalidSpellTier;
                }

                // each tier above the first opens at a character level of its own. Only a raise is
                // held to it, as a tier can always be lowered. The result set has no code for an
                // unmet level, so the tier is answered as not allowed
                if (tier > spellManager.GetEffectiveTier(spell4BaseId, specIndex)
                    && player.Level < TierLevelRequirement(baseInfo.GetSpellInfo(tier).Entry.TierIndex))
                {
                    return LimitedActionSetResult.InvalidSpellTier;
                }
            }

            // the AMP selection is judged over the whole set the action set would hold afterwards,
            // which is what the method does, so a refused one is never answered with Result Ok
            if (newAmps.Count > 0)
            {
                LimitedActionSetResult amps = spellManager.ValidateAmps(specIndex, newAmps);
                if (amps != LimitedActionSetResult.Ok)
                    return amps;
            }

            // the spend last, its being derived from the tiers above. The AMP selection cannot move
            // it: an AMP only ever unlocks an ability, and one unlocked by this commit comes back
            // at the tier it is unlocked at, which costs nothing
            int spend = 0;
            foreach ((UILocation _, uint spell4BaseId) in slots)
            {
                spend += ActionSet.CalculateTierCost(spell4BaseId, PlannedTier(spellManager, specIndex, tiers, requested, spell4BaseId));
            }

            if (spend > actionSet.TotalAbilityPoints)
                return LimitedActionSetResult.InsufficientAbilityPoints;

            return LimitedActionSetResult.Ok;
        }

        /// <summary>
        /// Cast the spell game formula 1054 names on supplied player, the one an accepted action set
        /// change is applied under.
        /// </summary>
        /// <remarks>
        /// It is cast by the server rather than the player, so no cooldown or cast already in
        /// progress stands in its way, and its only effect changes nothing on this side.
        /// </remarks>
        private void CastActionSetUpdateSpell(IPlayer player)
        {
            GameFormulaEntry entry = gameTableManager.GameFormula.GetEntry(1054);
            if (entry == null || gameTableManager.Spell4.GetEntry(entry.Dataint0) == null)
                return;

            player.CastSpell(entry.Dataint0, new SpellParameters
            {
                UserInitiatedSpellCast = false
            });
        }

        /// <summary>
        /// The character level supplied tier index opens at, 0 for one with no requirement.
        /// </summary>
        private uint TierLevelRequirement(uint tierIndex)
        {
            return gameTableManager.Spell4TierRequirements.Entries
                .FirstOrDefault(e => e.TierIndex == tierIndex)?.LevelRequirement ?? 0u;
        }

        /// <summary>
        /// Whether supplied base spell is one of the path abilities, by its spell type.
        /// </summary>
        private bool IsPathAbility(uint spell4BaseId)
        {
            string enumName = spellInfoManager.GetSpellBaseInfo(spell4BaseId)?.SpellType?.EnumName;
            return enumName != null && enumName.StartsWith("Path"); // TODO: this is a hack, fix this when Paths are properly implemented
        }

        /// <summary>
        /// The tier an ability would stand at in supplied action set once the request has been
        /// applied.
        /// </summary>
        private static byte PlannedTier(ISpellManager spellManager, byte specIndex,
            Dictionary<uint, byte> tiers, Dictionary<uint, byte> requested, uint spell4BaseId)
        {
            if (spellManager.GetSpell(spell4BaseId) == null || !spellManager.IsAbilityUnlocked(spell4BaseId, specIndex))
            {
                return 0;
            }

            if (requested.TryGetValue(spell4BaseId, out byte tier))
                return tier;

            return SlottedTier(spellManager, tiers, spell4BaseId);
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
