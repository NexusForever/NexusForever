namespace NexusForever.GameTable.Static
{
    [Flags]
    public enum Spell4HitResultFlags
    {
        None          = 0x00,
        Unknown01     = 0x01,

        /// <summary>
        /// Hits skip the deflect roll, the second hit of a multi-hit included.
        /// </summary>
        NoDeflect     = 0x02,

        /// <summary>
        /// Hits skip the crit roll, the second hit of a multi-hit included.
        /// </summary>
        NoCrit        = 0x04,

        /// <summary>
        /// May force the hit to be avoided, only the test spell 3539 uses it.
        /// </summary>
        Unknown08     = 0x08,

        /// <summary>
        /// The first hit always crits.
        /// </summary>
        ForceCritical = 0x10,

        /// <summary>
        /// The first hit is always a normal hit.
        /// </summary>
        ForceHit      = 0x20
    }
}
