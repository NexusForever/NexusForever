namespace NexusForever.Game.Static.Spell
{
    /// <summary>
    /// Field of a spell that is changed by a <see cref="SpellEffectType.ModifySpell"/> effect.
    /// </summary>
    /// <remarks>
    /// The values differ from <see cref="SpellEffectModificationParameter"/>.
    /// </remarks>
    public enum SpellModificationParameter
    {
        CastTime                      = 0,
        TargetMaxRange                = 2,
        SpellCoolDown                 = 3,
        CasterInnateRequirementValue0 = 5,
        CasterInnateRequirementValue1 = 6,
        InnateCost0                   = 8,
        InnateCost1                   = 9,
        ChannelMaxTime                = 11,
        ChannelPulseTime              = 12
    }
}
