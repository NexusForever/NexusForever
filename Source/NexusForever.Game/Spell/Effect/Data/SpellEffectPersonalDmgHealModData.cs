using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Effect.Data
{
    public class SpellEffectPersonalDmgHealModData : ISpellEffectPersonalDmgHealModData
    {
        public Spell4EffectsEntry Entry { get; private set; }
        public PersonalDmgHealModType Type { get; private set; }
        public float Multiplier { get; private set; }

        public void Populate(Spell4EffectsEntry entry)
        {
            Entry      = entry;
            Type       = (PersonalDmgHealModType)entry.DataBits00;
            Multiplier = BitConverter.UInt32BitsToSingle(entry.DataBits02);
        }
    }
}
