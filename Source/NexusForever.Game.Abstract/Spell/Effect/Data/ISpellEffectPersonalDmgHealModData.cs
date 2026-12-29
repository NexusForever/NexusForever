using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Abstract.Spell.Effect.Data
{
    public interface ISpellEffectPersonalDmgHealModData : ISpellEffectData
    {
        PersonalDmgHealModType Type { get; }
        float Multiplier { get; }
    }
}
