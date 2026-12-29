namespace NexusForever.Game.Static.Spell
{
    [Flags]
    public enum SpellEffectFlags
    {
        None                = 0x00,
        TravelDelay         = 0x01,
        CancelOnly          = 0x02,
        NoVariance          = 0x10,
        NoHealingMultiplier = 0x40000,
        NoMultiHit          = 0x80000,
    }
}
