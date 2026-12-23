using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Abstract.Spell.Modification;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Spell;

namespace NexusForever.Game.Spell.Modification
{
    public class SpellModificationManager : ISpellModificationManager
    {
        private IUnitEntity owner;

        private readonly Dictionary</*effectId*/uint, (ISpellEffectModifySpellData Data, List<Spell4ModificationEntry> Entries)> spellModifications = [];
        private readonly Dictionary</*effectId*/uint, (ISpellEffectModifySpellEffectData Data, List<Spell4EffectModificationEntry> Entries)> spellEffectModifications = [];
        private bool changed;

        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;

        public SpellModificationManager(
            IGameTableManager gameTableManager)
        {
            this.gameTableManager = gameTableManager;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="ISpellModificationManager"/> with supplied <see cref="IUnitEntity"/> owner.
        /// </summary>
        public void Initialise(IUnitEntity owner)
        {
            if (this.owner != null)
                throw new InvalidOperationException("SpellModificationManager already initialised.");

            this.owner = owner;
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            if (!changed || owner is not IPlayer player || player.IsLoading)
                return;

            // The client only applies modifications to its spells when it receives this message,
            // it must come after the message that adds or removes the effect.
            player.Session.EnqueueMessageEncrypted(new ServerSpellModificationUpdate());
            changed = false;
        }

        /// <summary>
        /// Invoked when the owner is added to a map.
        /// </summary>
        public void OnAddToMap()
        {
            // the client creates the owner again on every map and loses the modified values of its spells
            if (spellModifications.Count > 0 || spellEffectModifications.Count > 0)
                changed = true;
        }

        /// <summary>
        /// Add the modifications of a spell effect that changes other spells of the owner.
        /// </summary>
        public void AddSpellModification(uint effectId, ISpellEffectModifySpellData data)
        {
            spellModifications[effectId] = (data, gameTableManager.Spell4Modification.Entries
                .Where(e => e.Spell4EffectsId == data.Entry.Id)
                .ToList());
            changed = true;
        }

        /// <summary>
        /// Add the modifications of a spell effect that changes effects of other spells of the owner.
        /// </summary>
        public void AddSpellEffectModification(uint effectId, ISpellEffectModifySpellEffectData data)
        {
            spellEffectModifications[effectId] = (data, gameTableManager.Spell4EffectModification.Entries
                .Where(e => e.Spell4EffectsId == data.Entry.Id)
                .ToList());
            changed = true;
        }

        /// <summary>
        /// Remove the modifications that were added by the supplied spell effect.
        /// </summary>
        public void RemoveModification(uint effectId)
        {
            if (spellModifications.Remove(effectId) | spellEffectModifications.Remove(effectId))
                changed = true;
        }

        /// <summary>
        /// Return <see cref="Spell4Entry"/> of the supplied <see cref="ISpellInfo"/> with all modifications of the owner.
        /// </summary>
        /// <remarks>
        /// This is a copy if there is a modification for the spell, otherwise the game table entry.
        /// </remarks>
        public Spell4Entry GetSpellEntry(ISpellInfo spellInfo)
        {
            List<SpellModification> modifications = spellModifications.Values
                .Where(m => IsModified(m.Data, spellInfo))
                .SelectMany(m => m.Entries)
                .Select(e => new SpellModification(e))
                .ToList();

            if (modifications.Count == 0)
                return spellInfo.Entry;

            Spell4Entry entry = spellInfo.Entry.Clone();
            foreach (IGrouping<uint, SpellModification> group in modifications.GroupBy(m => m.Parameter))
                Modify(entry, (SpellModificationParameter)group.Key, group);

            return entry;
        }

        /// <summary>
        /// Return <see cref="Spell4EffectsEntry"/> of the supplied <see cref="ISpellInfo"/> with all modifications of the owner.
        /// </summary>
        /// <remarks>
        /// This is a copy if there is a modification for the effect, otherwise the supplied entry.
        /// </remarks>
        public Spell4EffectsEntry GetSpellEffectEntry(ISpellInfo spellInfo, Spell4EffectsEntry entry)
        {
            List<SpellModification> modifications = spellEffectModifications.Values
                .SelectMany(m => GetModifications(m.Data, m.Entries, spellInfo, entry))
                .Select(e => new SpellModification(e))
                .ToList();

            if (modifications.Count == 0)
                return entry;

            entry = entry.Clone();
            foreach (IGrouping<uint, SpellModification> group in modifications.GroupBy(m => m.Parameter))
                Modify(entry, (SpellEffectModificationParameter)group.Key, group);

            return entry;
        }

        private static bool IsModified(ISpellEffectModifySpellData data, ISpellInfo spellInfo)
        {
            if (data.SpellBaseId != 0u)
                return data.SpellBaseId == spellInfo.Entry.Spell4BaseIdBaseSpell;

            return data.SpellGroupId != 0u && spellInfo.SpellGroups.Contains(data.SpellGroupId);
        }

        private IEnumerable<Spell4EffectModificationEntry> GetModifications(ISpellEffectModifySpellEffectData data, List<Spell4EffectModificationEntry> entries, ISpellInfo spellInfo, Spell4EffectsEntry entry)
        {
            if (data.Spell4EffectId != 0u)
                return data.Spell4EffectId == entry.Id ? entries : [];

            if (data.SpellEffectGroupId != 0u)
            {
                Spell4EffectGroupListEntry groupList = gameTableManager.Spell4EffectGroupList.GetEntry(entry.Spell4EffectGroupListId);
                return groupList != null && groupList.SpellEffectGroupIds.Contains(data.SpellEffectGroupId) ? entries : [];
            }

            bool isModified = data.SpellBaseId != 0u
                ? data.SpellBaseId == spellInfo.Entry.Spell4BaseIdBaseSpell
                : data.SpellGroupId != 0u && spellInfo.SpellGroups.Contains(data.SpellGroupId);

            // a whole spell is selected here, the modification decides which of its effects are changed
            return isModified ? entries.Where(e => e.EffectTypeEnum == (uint)entry.EffectType) : [];
        }

        private static void Modify(Spell4Entry entry, SpellModificationParameter parameter, IEnumerable<SpellModification> modifications)
        {
            switch (parameter)
            {
                case SpellModificationParameter.CastTime:
                    entry.CastTime = ToUInt(CalculateSum(modifications, entry.CastTime));
                    break;
                case SpellModificationParameter.TargetMaxRange:
                    entry.TargetMaxRange = CalculateSum(modifications, entry.TargetMaxRange);
                    break;
                case SpellModificationParameter.SpellCoolDown:
                    entry.SpellCoolDown = ToUInt(CalculateSum(modifications, entry.SpellCoolDown));
                    break;
                case SpellModificationParameter.CasterInnateRequirementValue0:
                    entry.CasterInnateRequirementValues[0] = ToUInt(CalculateSum(modifications, entry.CasterInnateRequirementValues[0]));
                    break;
                case SpellModificationParameter.CasterInnateRequirementValue1:
                    entry.CasterInnateRequirementValues[1] = ToUInt(CalculateSum(modifications, entry.CasterInnateRequirementValues[1]));
                    break;
                case SpellModificationParameter.InnateCost0:
                    entry.InnateCosts[0] = ToUInt(CalculateSum(modifications, entry.InnateCosts[0]));
                    break;
                case SpellModificationParameter.InnateCost1:
                    entry.InnateCosts[1] = ToUInt(CalculateSum(modifications, entry.InnateCosts[1]));
                    break;
                case SpellModificationParameter.ChannelMaxTime:
                    entry.ChannelMaxTime = ToUInt(CalculateSum(modifications, entry.ChannelMaxTime));
                    break;
                case SpellModificationParameter.ChannelPulseTime:
                    entry.ChannelPulseTime = ToUInt(CalculateSum(modifications, entry.ChannelPulseTime));
                    break;
            }
        }

        private void Modify(Spell4EffectsEntry entry, SpellEffectModificationParameter parameter, IEnumerable<SpellModification> modifications)
        {
            SpellEffectTypeEntry typeEntry = gameTableManager.SpellEffectType.GetEntry((uint)entry.EffectType);

            switch (parameter)
            {
                case SpellEffectModificationParameter.TargetFlags:
                    entry.TargetFlags = (SpellEffectTargetFlags)ToUInt(CalculateChain(modifications, (uint)entry.TargetFlags));
                    break;
                case SpellEffectModificationParameter.DamageType:
                    entry.DamageType = (DamageType)ToUInt(CalculateChain(modifications, (uint)entry.DamageType));
                    break;
                case SpellEffectModificationParameter.DelayTime:
                    entry.DelayTime = ToUInt(CalculateSum(modifications, entry.DelayTime));
                    break;
                case SpellEffectModificationParameter.TickTime:
                    entry.TickTime = ToUInt(CalculateSum(modifications, entry.TickTime));
                    break;
                case SpellEffectModificationParameter.DurationTime:
                    entry.DurationTime = ToUInt(CalculateSum(modifications, entry.DurationTime));
                    break;
                case SpellEffectModificationParameter.Flags:
                    entry.Flags = (SpellEffectFlags)ToUInt(CalculateChain(modifications, (uint)entry.Flags));
                    break;
                case SpellEffectModificationParameter.DataBits00:
                    entry.DataBits00 = ModifyDataBits(modifications, entry.DataBits00, typeEntry?.DataType00);
                    break;
                case SpellEffectModificationParameter.DataBits01:
                    entry.DataBits01 = ModifyDataBits(modifications, entry.DataBits01, typeEntry?.DataType01);
                    break;
                case SpellEffectModificationParameter.DataBits02:
                    entry.DataBits02 = ModifyDataBits(modifications, entry.DataBits02, typeEntry?.DataType02);
                    break;
                case SpellEffectModificationParameter.DataBits03:
                    entry.DataBits03 = ModifyDataBits(modifications, entry.DataBits03, typeEntry?.DataType03);
                    break;
                case SpellEffectModificationParameter.DataBits04:
                    entry.DataBits04 = ModifyDataBits(modifications, entry.DataBits04, typeEntry?.DataType04);
                    break;
                case SpellEffectModificationParameter.DataBits05:
                    entry.DataBits05 = ModifyDataBits(modifications, entry.DataBits05, typeEntry?.DataType05);
                    break;
            }
        }

        private static uint ModifyDataBits(IEnumerable<SpellModification> modifications, uint dataBits, uint? dataType)
        {
            return dataType switch
            {
                0 or 3 => BitConverter.SingleToUInt32Bits(CalculateSum(modifications, BitConverter.UInt32BitsToSingle(dataBits))),
                1      => (uint)(int)CalculateSum(modifications, (int)dataBits),
                _      => ToUInt(CalculateSum(modifications, dataBits))
            };
        }

        /// <summary>
        /// Returns the modified value for a field where modifications of the same priority add up.
        /// </summary>
        private static float CalculateSum(IEnumerable<SpellModification> modifications, float baseValue)
        {
            float value = baseValue;
            foreach (IGrouping<uint, SpellModification> priority in modifications.GroupBy(m => m.Priority).OrderBy(g => g.Key))
            {
                float change = priority
                    .Where(m => m.Type != SpellModificationType.Clamp)
                    .Sum(m => m.Calculate(baseValue, value));

                // a clamp limits the change of its priority and not the value
                SpellModification clamp = priority.FirstOrDefault(m => m.Type == SpellModificationType.Clamp);
                if (clamp != null)
                    change = clamp.Calculate(baseValue, change);

                value += change;
            }

            return value;
        }

        /// <summary>
        /// Returns the modified value for a field where every modification replaces the result of the previous one.
        /// </summary>
        private static float CalculateChain(IEnumerable<SpellModification> modifications, float baseValue)
        {
            return modifications
                .OrderBy(m => m.Priority)
                .Aggregate(baseValue, (value, m) => m.Calculate(baseValue, value));
        }

        private static uint ToUInt(float value)
        {
            return (uint)MathF.Max(0f, value);
        }
    }
}
