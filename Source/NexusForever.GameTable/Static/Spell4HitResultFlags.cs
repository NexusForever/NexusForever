namespace NexusForever.GameTable.Static
{
    [Flags]
    public enum Spell4HitResultFlags
    {
        None            = 0x00,
        Unknown01       = 0x01,
        NoDeflect       = 0x02,
        NoCrit          = 0x04,
        Unknown08       = 0x08,
        AlwaysCritNoDeflect      = 0x10,
        NoCritOrDeflect = 0x20
    }
}
