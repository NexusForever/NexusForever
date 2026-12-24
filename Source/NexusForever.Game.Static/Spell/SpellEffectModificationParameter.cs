namespace NexusForever.Game.Static.Spell
{
    /// <summary>
    /// Field of a spell effect that is changed by a <see cref="SpellEffectType.ModifySpellEffect"/> effect.
    /// </summary>
    /// <remarks>
    /// The values differ from <see cref="SpellModificationParameter"/>.
    /// </remarks>
    public enum SpellEffectModificationParameter
    {
        TargetFlags  = 0,
        DamageType   = 1,
        DelayTime    = 2,
        TickTime     = 3,
        DurationTime = 4,
        Flags        = 5,
        DataBits00   = 6,
        DataBits01   = 7,
        DataBits02   = 8,
        DataBits03   = 9,
        DataBits04   = 10,
        DataBits05   = 11
    }
}
