namespace NexusForever.Game.Static.Spell
{
    /// <summary>
    /// What a <see cref="SpellEffectType.PersonalDmgHealMod"/> effect changes between its caster and its target.
    /// </summary>
    /// <remarks>
    /// TODO: 3 to 5 lower the damage the target deals to the caster and 6 to 8 raise the damage it takes from the caster,
    /// each for one damage type. Some of them are limited to a spell group.
    /// </remarks>
    public enum PersonalDmgHealModType
    {
        /// <summary>
        /// Healing the target receives from the caster of the effect.
        /// </summary>
        HealingFromCaster = 12
    }
}
