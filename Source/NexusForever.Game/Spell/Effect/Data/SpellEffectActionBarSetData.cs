using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Effect.Data
{
    public class SpellEffectActionBarSetData : ISpellEffectActionBarSetData
    {
        public Spell4EffectsEntry Entry { get; private set; }
        public uint ActionBarShortcutSetId { get; private set; }
        public SpellEffectActionBarType ActionBarType { get; private set; }

        public void Populate(Spell4EffectsEntry entry)
        {
            Entry                  = entry;
            ActionBarShortcutSetId = entry.DataBits00;
            ActionBarType          = (SpellEffectActionBarType)entry.DataBits02;
        }
    }
}
