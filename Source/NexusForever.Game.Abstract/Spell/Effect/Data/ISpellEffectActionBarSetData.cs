using NexusForever.Game.Static.Spell.Effect;

namespace NexusForever.Game.Abstract.Spell.Effect.Data
{
    public interface ISpellEffectActionBarSetData : ISpellEffectData
    {
        uint ActionBarShortcutSetId { get; }
        SpellEffectActionBarType ActionBarType { get; }
    }
}
