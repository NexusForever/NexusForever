using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Modification
{
    /// <summary>
    /// A single change of one field, for a spell or a spell effect.
    /// </summary>
    public class SpellModification
    {
        /// <summary>
        /// <see cref="SpellModificationParameter"/> or <see cref="SpellEffectModificationParameter"/>.
        /// </summary>
        public uint Parameter { get; }
        public uint Priority { get; }
        public SpellModificationType Type { get; }

        private readonly float data00;
        private readonly float data01;
        private readonly float data02;
        private readonly float data03;

        public SpellModification(Spell4ModificationEntry entry)
        {
            Parameter = entry.ModificationParameterEnum;
            Priority  = entry.Priority;
            Type      = (SpellModificationType)entry.ModificationTypeEnum;
            data00    = entry.Data00;
            data01    = entry.Data01;
            data02    = entry.Data02;
            data03    = entry.Data03;
        }

        public SpellModification(Spell4EffectModificationEntry entry)
        {
            Parameter = entry.ModificationParameterEnum;
            Priority  = entry.Priority;
            Type      = (SpellModificationType)entry.ModificationTypeEnum;
            data00    = entry.Data00;
            data01    = entry.Data01;
            data02    = entry.Data02;
            data03    = entry.Data03;
        }

        /// <summary>
        /// Returns the change for <see cref="SpellModificationType.Add"/> and <see cref="SpellModificationType.Multiply"/>, for other types the new value.
        /// </summary>
        public float Calculate(float baseValue, float value)
        {
            return Type switch
            {
                SpellModificationType.Add      => GetChange((data00 - 1f) * baseValue + data01, data02 - value, data03 != 0f),
                SpellModificationType.Multiply => GetChange((data00 - 1f) * value, data01 - value, data02 != 0f),
                SpellModificationType.Clamp    => data01 != 0f ? MathF.Max(data00, value) : MathF.Min(data00, value),
                SpellModificationType.Replace  => data00,
                SpellModificationType.Bits     => data01 != 0f ? (uint)value | (uint)data00 : (uint)value & ~(uint)data00,
                _                              => 0f
            };
        }

        /// <summary>
        /// Returns the change in the allowed direction without passing the limit.
        /// </summary>
        private static float GetChange(float change, float limit, bool decrease)
        {
            return decrease
                ? MathF.Max(MathF.Min(change, 0f), MathF.Min(limit, 0f))
                : MathF.Min(MathF.Max(change, 0f), MathF.Max(limit, 0f));
        }
    }
}
