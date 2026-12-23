namespace NexusForever.Game.Abstract.Spell.Effect.Data
{
    public interface ISpellEffectModifySpellData : ISpellEffectData
    {
        uint SpellBaseId { get; }
        uint SpellGroupId { get; }
    }
}
