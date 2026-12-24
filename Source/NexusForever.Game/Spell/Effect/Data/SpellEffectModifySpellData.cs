using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Effect.Data
{
    public class SpellEffectModifySpellData : ISpellEffectModifySpellData
    {
        public Spell4EffectsEntry Entry { get; private set; }
        public uint SpellBaseId { get; private set; }
        public uint SpellGroupId { get; private set; }

        public void Populate(Spell4EffectsEntry entry)
        {
            Entry        = entry;
            SpellBaseId  = entry.DataBits00;
            SpellGroupId = entry.DataBits01;
        }
    }
}
