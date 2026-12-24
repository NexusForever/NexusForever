using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Effect.Data
{
    public class SpellEffectModifySpellEffectData : ISpellEffectModifySpellEffectData
    {
        public Spell4EffectsEntry Entry { get; private set; }
        public uint Spell4EffectId { get; private set; }
        public uint SpellEffectGroupId { get; private set; }
        public uint SpellBaseId { get; private set; }
        public uint SpellGroupId { get; private set; }

        public void Populate(Spell4EffectsEntry entry)
        {
            Entry              = entry;
            Spell4EffectId     = entry.DataBits00;
            SpellEffectGroupId = entry.DataBits01;

            // the client ignores the spell base and spell group if this is not set
            if (entry.DataBits04 != 0u)
            {
                SpellBaseId  = entry.DataBits02;
                SpellGroupId = entry.DataBits03;
            }
        }
    }
}
