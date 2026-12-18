using System.Collections.Generic;
using System.Linq;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Abilities;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Abilities;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Spell
{
    /// <summary>
    /// Give one or more of an action set's AMPs up against a credit cost.
    /// </summary>
    /// <remarks>
    /// The message names a respec type and, for a single AMP or a whole category, which one. The
    /// AMPs that actually come free, the cost and the legality of what would be left are all worked
    /// out here. The cost is the client's own formula, so the figure its confirmation dialog shows 
    /// is the figure charged.
    /// <para>
    /// A refusal is silent. Nothing is removed, nothing is charged and the only reply is the spec's
    /// unchanged AMP list, which leaves the client's view of the spec correct without telling it
    /// why: the client has no refusal reply for this message and never sends one it would refuse
    /// itself, so every refusal here comes from a client whose view has gone stale or from one that
    /// was changed. The client's own refusals: no AMP selected, a respec in combat, a respec type
    /// it does not know, are all checked again, because its only check on whether the owner can
    /// pay is a greyed out confirmation button, which makes the balance check below the sole one.
    /// </para>
    /// <para>
    /// On success the fresh AMP list goes out first and the charge follows it, the order retail
    /// used. No result message is sent in either case.
    /// </para>
    /// </remarks>
    public class ClientRespecAmpsHandler : IMessageHandler<IWorldSession, ClientRespecAmps>
    {
        public void HandleMessage(IWorldSession session, ClientRespecAmps respecAmps)
        {
            IPlayer player = session.Player;
            ISpellManager spellManager = player.SpellManager;

            byte specIndex = respecAmps.SpecIndex;

            // the reply has to name a spec either way, so a spec index with no action set behind it
            // is answered with the active one
            IActionSet actionSet = specIndex < ActionSet.MaxActionSets ? spellManager.GetActionSet(specIndex)
                : spellManager.GetActionSet(spellManager.ActiveActionSet);

            if (CanRespec(player, specIndex, actionSet, respecAmps, out ulong cost))
            {
                actionSet.RemoveAmp(respecAmps.RespecType, respecAmps.Value);

                // a deselected AMP locks the SpellLevel rows it gated, in this spec only
                spellManager.RefreshGatedSpells();

                session.EnqueueMessageEncrypted(actionSet.BuildServerAmpList());

                // freeing no power costs nothing, and a charge of nothing is not sent
                if (cost > 0ul)
                    player.CurrencyManager.CurrencySubtractAmount(CurrencyType.Credits, cost);

                return;
            }

            session.EnqueueMessageEncrypted(actionSet.BuildServerAmpList());
        }

        /// <summary>
        /// Whether the respec may go ahead, and what it costs in credits.
        /// </summary>
        /// <remarks>
        /// Every condition is checked before anything is removed or charged, so a refusal leaves
        /// the action set and the balance exactly as they were.
        /// </remarks>
        private static bool CanRespec(IPlayer player, byte specIndex, IActionSet actionSet,
            ClientRespecAmps respecAmps, out ulong cost)
        {
            cost = 0ul;

            if (player.InCombat)
                return false;

            // the client has no spec argument anywhere on this path and prices the respec against
            // the spec it is playing, so any other index is a request it cannot have made
            if (specIndex >= ActionSet.MaxActionSets || specIndex != player.SpellManager.ActiveActionSet)
                return false;

            // the formula has no value below this level, and no AMP can be selected that early
            if (player.Level < AmpRespecCost.MinimumLevel)
                return false;

            switch (respecAmps.RespecType)
            {
                case AmpRespecType.Full:
                    break;
                case AmpRespecType.Section:
                    if (GameTableManager.Instance.EldanAugmentationCategory.GetEntry(respecAmps.Value) == null)
                        return false;
                    break;
                case AmpRespecType.Single:
                    if (respecAmps.Value > ushort.MaxValue || actionSet.GetAmp((ushort)respecAmps.Value) == null)
                        return false;
                    break;
                default:
                    return false;
            }

            List<IActionSetAmp> removal = actionSet.GetAmpRemovalSet(respecAmps.RespecType, respecAmps.Value);

            if (respecAmps.RespecType == AmpRespecType.Single)
            {
                // what would be left has to be a selection its owner could have built in the first
                // place. Taking one AMP out of a category can leave a higher tier of that category
                // open on too little power, which is why this type alone needs the check: a whole
                // category and a whole action set both leave nothing behind that could depend on
                // what went, since neither requirement nor tier threshold crosses a category.
                HashSet<uint> removed = removal.Select(a => a.Entry.Id).ToHashSet();

                IEnumerable<EldanAugmentationEntry> remaining = actionSet.Amps
                    .Where(a => !removed.Contains(a.Entry.Id))
                    .Select(a => a.Entry);

                if (player.SpellManager.ValidateAmpSelection(remaining) != LimitedActionSetResult.Ok)
                    return false;
            }

            uint power = (uint)removal.Sum(a => a.Entry.PowerCost);

            cost = AmpRespecCost.Calculate(respecAmps.RespecType, player.Level, power);

            return player.CurrencyManager.CanAfford(CurrencyType.Credits, cost);
        }
    }
}
