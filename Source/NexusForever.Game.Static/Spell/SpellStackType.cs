namespace NexusForever.Game.Static.Spell
{
    public enum SpellStackType
    {
        /// <summary>
        /// The stack cap counts the casts of all casters on the target.
        /// </summary>
        PerTarget = 0,

        /// <summary>
        /// The stack cap counts the casts of each caster on the target separately.
        /// </summary>
        PerCaster = 1
    }
}
