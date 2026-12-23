namespace NexusForever.Game.Abstract.Spell.Effect.Data
{
    public interface ISpellEffectModifySpellEffectData : ISpellEffectData
    {
        uint Spell4EffectId { get; }
        uint SpellEffectGroupId { get; }
        uint SpellBaseId { get; }
        uint SpellGroupId { get; }
    }
}
