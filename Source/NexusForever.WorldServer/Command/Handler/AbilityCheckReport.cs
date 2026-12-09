using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Entity;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Abilities;
using NexusForever.Game.Static.Prerequisite;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.WorldServer.Command.Handler
{
    /// <summary>
    /// Formats what the server holds about a character's abilities, AMPs and action sets as chat
    /// lines, so it can be compared against the character's own windows in game.
    /// </summary>
    /// <remarks>
    /// Read only throughout: nothing here adds to or removes from a collection, saves, or sends
    /// anything of its own. The caller sends the lines. Rows are ordered by slot or by id so two
    /// runs of the same command can be compared line by line, and every value is taken from the
    /// accessor the server itself uses rather than worked out a second way, so a figure that
    /// disagrees with the client is a disagreement with the server and not with this file.
    /// </remarks>
    public static class AbilityCheckReport
    {

        public const int MaxLineLength = 99;

        private const int nameWidth = 26;

        public const string Separator = "------------------------------";

        /// <summary>
        /// Resolve an optional spec index against the action sets the character has, returning the
        /// active one when none was supplied.
        /// </summary>
        /// <remarks>
        /// An index outside the action sets is reported rather than thrown on, so no command can
        /// be made to fail by its argument.
        /// </remarks>
        public static bool TryResolveSpec(IPlayer player, byte? spec, out byte specIndex, out string error)
        {
            specIndex = spec ?? player.SpellManager.ActiveActionSet;
            error     = null;

            if (specIndex >= ActionSet.MaxActionSets)
            {
                error = $"spec {specIndex} does not exist";
                return false;
            }

            return true;
        }

        /// <summary>
        /// The slots of supplied action set, one line each.
        /// </summary>
        public static List<string> LimitedActionSet(IPlayer player, byte specIndex)
        {
            var lines = new List<string>();

            IActionSet actionSet = player.SpellManager.GetActionSet(specIndex);

            List<IActionSetShortcut> shortcuts = actionSet.Actions
                .OrderBy(s => (uint)s.Location)
                .ToList();

            lines.Add($"las spec {specIndex}{ActiveSuffix(player, specIndex)}: "
                + $"{shortcuts.Count} of {ActionSet.MaxActionCount} slots used");

            foreach (IActionSetShortcut shortcut in shortcuts)
            {
                string name = shortcut.ShortcutType == ShortcutType.SpellbookItem
                    ? SpellName(shortcut.ObjectId)
                    : "";

                lines.Add($"  slot {(uint)shortcut.Location,2} {shortcut.Location,-11} "
                    + $"{shortcut.ShortcutType,-13} id {shortcut.ObjectId,6} t{shortcut.Tier} {name}");
            }

            return lines;
        }

        /// <summary>
        /// The ability point totals, the per action set spend, and the tier of every slotted
        /// ability of the active action set.
        /// </summary>
        public static List<string> AbilityPoints(IPlayer player)
        {
            var lines = new List<string>();

            ISpellManager spellManager = player.SpellManager;
            byte active = spellManager.ActiveActionSet;

            int total = spellManager.TotalAbilityPoints;
            uint bonus = spellManager.BonusAbilityPoints;
            uint matrix = ActionSet.MatrixAbilityPoints;
            int curve = ActionSet.CalculateAbilityPointTotal(player.Level, 0u, 0u);

            lines.Add($"level {player.Level}");
            lines.Add($"ability points total {total} = level curve {curve} "
                + $"+ bonus {bonus}/{SpellManager.MaxBonusAbilityPoints} + matrix {matrix} (stub)");

            for (byte i = 0; i < ActionSet.MaxActionSets; i++)
            {
                IActionSet actionSet = spellManager.GetActionSet(i);

                int slotted = actionSet.Actions
                    .Count(a => a.ShortcutType == ShortcutType.SpellbookItem);

                lines.Add($"  spec {i}{ActiveSuffix(player, i)}: spent {actionSet.SpentAbilityPoints}, "
                    + $"available {actionSet.AbilityPoints}, {slotted} slotted abilities");
            }

            lines.Add(spellManager.SentAbilityPoints < 0
                ? "last sent to client: nothing sent yet"
                : $"last sent to client: available {spellManager.SentAbilityPoints}, "
                    + $"total {spellManager.SentTotalAbilityPoints}");

            lines.Add($"slotted abilities of spec {active}:");

            foreach (IActionSetShortcut shortcut in SpellbookShortcuts(spellManager, active))
            {
                byte stored    = StoredTier(spellManager, active, shortcut);
                byte effective = spellManager.GetEffectiveTier(shortcut.ObjectId, active);

                lines.Add($"  base {shortcut.ObjectId,6} stored t{stored} eff t{effective} "
                    + $"cost {ActionSet.CalculateTierCost(shortcut.ObjectId, effective),2} "
                    + $"{SpellName(shortcut.ObjectId)}");
            }

            return lines;
        }

        /// <summary>
        /// The AMP budget of supplied action set, its selection by category, the category tier
        /// thresholds, and what a respec of each kind would cost right now.
        /// </summary>
        public static List<string> Amps(IPlayer player, byte specIndex)
        {
            var lines = new List<string>();

            ISpellManager spellManager = player.SpellManager;
            IActionSet actionSet       = spellManager.GetActionSet(specIndex);

            List<EldanAugmentationEntry> selection = actionSet.Amps
                .Select(a => a.Entry)
                .OrderBy(e => e.EldanAugmentationCategoryId)
                .ThenBy(e => e.CategoryTier)
                .ThenBy(e => e.Id)
                .ToList();

            byte limit  = actionSet.AmpPointLimit;
            uint spent  = (uint)selection.Sum(e => e.PowerCost);

            // the flat base is the limit at the level the grant starts from, where the per level
            // term is 0 and neither additive source is counted
            byte flatBase = ActionSet.CalculateAmpPointLimit(ActionSet.AmpPointLevelFloor, 0, 0u);
            int levelPart = limit - flatBase - spellManager.BonusAmpPower - (int)ActionSet.MatrixAmpPower;

            lines.Add($"amp spec {specIndex}{ActiveSuffix(player, specIndex)}: limit {limit} = "
                + $"level {levelPart} + base {flatBase} + bonus {spellManager.BonusAmpPower} "
                + $"+ matrix {ActionSet.MatrixAmpPower} (stub)");
            lines.Add($"spent {spent}, available {actionSet.AmpPoints}, {selection.Count} AMPs selected");

            foreach (IGrouping<uint, EldanAugmentationEntry> group in selection
                .GroupBy(e => e.EldanAugmentationCategoryId)
                .OrderBy(g => g.Key))
            {
                uint tier1 = (uint)group.Where(e => e.CategoryTier == 0u).Sum(e => e.PowerCost);
                uint tier12 = (uint)group.Where(e => e.CategoryTier < 2u).Sum(e => e.PowerCost);

                EldanAugmentationCategoryEntry category = GameTableManager.Instance
                    .EldanAugmentationCategory.GetEntry(group.Key);

                lines.Add($"  category {group.Key,3} {Clip(Text(category?.LocalizedTextIdName ?? 0u), nameWidth)}: "
                    + $"{group.Count()} AMPs, tier1 power {tier1}, tier1+2 power {tier12}");

                if (category == null)
                    lines.Add("    no category row, so neither threshold can be read");
                else
                {
                    lines.Add($"    tier 2 needs {category.Tier2CostAmount00} "
                        + $"{Gate(tier1 >= category.Tier2CostAmount00)}, "
                        + $"tier 3 needs {category.Tier3CostAmount00} "
                        + $"{Gate(tier12 >= category.Tier3CostAmount00)}");
                }

                foreach (EldanAugmentationEntry entry in group.OrderBy(e => e.CategoryTier).ThenBy(e => e.Id))
                {
                    lines.Add($"    amp {entry.Id,5} tier {entry.CategoryTier} power {entry.PowerCost} "
                        + $"cat {entry.EldanAugmentationCategoryId,3} "
                        + $"{Clip(Text(entry.LocalizedTextIdTitle), nameWidth)}");
                }
            }

            lines.Add($"respec cost at level {player.Level}, charging nothing:");

            if (player.Level < AmpRespecCost.MinimumLevel)
                lines.Add($"  below level {AmpRespecCost.MinimumLevel}, the formula has no value");
            else
            {
                uint fullPower = (uint)actionSet
                    .GetAmpRemovalSet(AmpRespecType.Full, 0u)
                    .Sum(a => a.Entry.PowerCost);

                lines.Add($"  Full: {fullPower} power, "
                    + $"{AmpRespecCost.Calculate(AmpRespecType.Full, player.Level, fullPower)} credits");

                foreach (EldanAugmentationEntry entry in selection)
                {
                    List<IActionSetAmp> removal = actionSet.GetAmpRemovalSet(AmpRespecType.Single, entry.Id);
                    uint power = (uint)removal.Sum(a => a.Entry.PowerCost);

                    lines.Add($"  Single amp {entry.Id,5}: {removal.Count} AMPs, {power} power, "
                        + $"{AmpRespecCost.Calculate(AmpRespecType.Single, player.Level, power)} credits");
                }
            }

            return lines;
        }

        /// <summary>
        /// The prerequisite gated abilities, their lock state in supplied action set and across
        /// every action set, and the lock state the client was last told.
        /// </summary>
        public static List<string> Gates(IPlayer player, byte specIndex)
        {
            var lines = new List<string>();

            ISpellManager spellManager = player.SpellManager;

            List<uint> gated = spellManager.GatedSpells.Keys.OrderBy(i => i).ToList();

            lines.Add($"gates spec {specIndex}{ActiveSuffix(player, specIndex)}: "
                + $"{gated.Count} gated abilities, * = stored tier differs from effective");

            foreach (uint spell4BaseId in gated)
            {
                uint prerequisiteId = spellManager.GatedSpells[spell4BaseId];

                string map = string.Join(" ", Enumerable
                    .Range(0, ActionSet.MaxActionSets)
                    .Select(i => spellManager.IsAbilityUnlocked(spell4BaseId, (byte)i) ? "U" : "L"));

                lines.Add($"  base {spell4BaseId,6} {Clip(SpellName(spell4BaseId), nameWidth)} "
                    + $"amp {GatingAmps(prerequisiteId)} specs {map}");

                byte stored    = StoredTier(spellManager, specIndex,
                    FindSpellbookShortcut(spellManager, specIndex, spell4BaseId), spell4BaseId);
                byte effective = spellManager.GetEffectiveTier(spell4BaseId, specIndex);
                bool unlocked  = spellManager.IsAbilityUnlocked(spell4BaseId, specIndex);
                bool? sent     = spellManager.GetSentGateState(spell4BaseId, specIndex);

                lines.Add($"  {(stored != effective ? "*" : " ")} spec {specIndex}: "
                    + $"{(unlocked ? "unlocked" : "locked")}, stored t{stored}, effective t{effective}, "
                    + $"sent {(sent == null ? "nothing" : sent.Value ? "unlocked" : "locked")}");
            }

            return lines;
        }

        /// <summary>
        /// The action sets, what each holds and what each has left.
        /// </summary>
        public static List<string> Specs(IPlayer player)
        {
            var lines = new List<string>();

            ISpellManager spellManager = player.SpellManager;

            // every action set exists from character creation and nothing gates one, so the
            // unlocked count is the whole array
            lines.Add($"active spec {spellManager.ActiveActionSet}, "
                + $"{ActionSet.MaxActionSets} of {ActionSet.MaxActionSets} specs unlocked, "
                + $"innate index {spellManager.InnateIndex}");

            for (byte i = 0; i < ActionSet.MaxActionSets; i++)
            {
                IActionSet actionSet = spellManager.GetActionSet(i);

                lines.Add($"  spec {i}{ActiveSuffix(player, i)}: {actionSet.Actions.Count()} slots, "
                    + $"{actionSet.Amps.Count()} AMPs, {actionSet.AbilityPoints} ability points, "
                    + $"{actionSet.AmpPoints} AMP points");
            }

            return lines;
        }

        private static string ActiveSuffix(IPlayer player, byte specIndex)
        {
            return specIndex == player.SpellManager.ActiveActionSet ? " (active)" : "";
        }

        private static string Gate(bool open)
        {
            return open ? "unlocked" : "locked";
        }

        private static IEnumerable<IActionSetShortcut> SpellbookShortcuts(ISpellManager spellManager, byte specIndex)
        {
            return spellManager.GetActionSet(specIndex).Actions
                .Where(a => a.ShortcutType == ShortcutType.SpellbookItem)
                .OrderBy(a => a.ObjectId);
        }

        /// <summary>
        /// The slot supplied base spell occupies in supplied action set, or null if it occupies
        /// none.
        /// </summary>
        /// <remarks>
        /// The lowest slot rather than the only one, so a stored action set holding the same
        /// ability twice is reported instead of throwing.
        /// </remarks>
        private static IActionSetShortcut FindSpellbookShortcut(ISpellManager spellManager, byte specIndex,
            uint spell4BaseId)
        {
            return spellManager.GetActionSet(specIndex).Actions
                .Where(a => a.ShortcutType == ShortcutType.SpellbookItem && a.ObjectId == spell4BaseId)
                .OrderBy(a => (uint)a.Location)
                .FirstOrDefault();
        }

        private static byte StoredTier(ISpellManager spellManager, byte specIndex, IActionSetShortcut shortcut)
        {
            return StoredTier(spellManager, specIndex, shortcut, shortcut.ObjectId);
        }

        /// <summary>
        /// The tier the character holds for supplied spell in supplied action set, before the gate
        /// is applied: the action set's own tier where it occupies a slot, else the character wide
        /// one, as the effective tier is worked out from.
        /// </summary>
        private static byte StoredTier(ISpellManager spellManager, byte specIndex,
            IActionSetShortcut shortcut, uint spell4BaseId)
        {
            if (shortcut != null)
                return shortcut.Tier;

            return spellManager.GetSpell(spell4BaseId)?.Tier ?? 0;
        }

        /// <summary>
        /// The AMPs supplied prerequisite names, as the ids of its Eldan augmentation checks.
        /// </summary>
        /// <remarks>
        /// A gate that checks something else, or one with no row, has no AMP to name.
        /// </remarks>
        private static string GatingAmps(uint prerequisiteId)
        {
            PrerequisiteEntry entry = GameTableManager.Instance.Prerequisite.GetEntry(prerequisiteId);
            if (entry == null)
                return $"none (prereq {prerequisiteId})";

            var ids = new List<uint>();
            for (int i = 0; i < entry.PrerequisiteTypeId.Length; i++)
            {
                if (entry.PrerequisiteTypeId[i] == PrerequisiteType.EldanAugmentation227)
                    ids.Add(entry.ObjectId[i]);
            }

            return ids.Count == 0
                ? $"none (prereq {prerequisiteId})"
                : string.Join(",", ids.OrderBy(i => i));
        }

        /// <summary>
        /// The localized name of supplied base spell, cut to <see cref="nameWidth"/>, or the base
        /// spell id where no name can be read.
        /// </summary>
        private static string SpellName(uint spell4BaseId)
        {
            ISpellBaseInfo baseInfo = LegacyServiceProvider.Provider
                .GetService<ISpellInfoManager>()
                ?.GetSpellBaseInfo(spell4BaseId);

            if (baseInfo?.Entry == null)
                return $"base {spell4BaseId}";

            string name = Text(baseInfo.Entry.LocalizedTextIdName);

            return name.Length == 0 ? $"base {spell4BaseId}" : Clip(name, nameWidth);
        }

        private static string Text(uint localizedTextId)
        {
            if (localizedTextId == 0u)
                return "";

            return GameTableManager.Instance.TextEnglish.GetEntry(localizedTextId) ?? "";
        }

        private static string Clip(string value, int width)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            value = value.Replace(Environment.NewLine, " ").Replace("\n", " ").Replace("\r", " ");

            return value.Length <= width ? value : value[..width];
        }
    }
}
