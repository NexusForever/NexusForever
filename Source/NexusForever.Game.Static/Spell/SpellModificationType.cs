namespace NexusForever.Game.Static.Spell
{
    /// <summary>
    /// How a spell modification changes a value.
    /// </summary>
    public enum SpellModificationType
    {
        /// <summary>
        /// Change by a share of the unmodified value and a flat amount, up to a limit.
        /// </summary>
        Add      = 0,

        /// <summary>
        /// Change by a share of the current value, up to a limit.
        /// </summary>
        Multiply = 1,

        /// <summary>
        /// Set a minimum or maximum.
        /// </summary>
        Clamp    = 2,
        Replace  = 3,

        /// <summary>
        /// Set or clear bits.
        /// </summary>
        Bits     = 4
    }
}
