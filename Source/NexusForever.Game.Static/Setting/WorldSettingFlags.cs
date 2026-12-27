namespace NexusForever.Game.Static.Setting
{
    [Flags]
    public enum WorldSettingFlags
    {
        None                    = 0x00,
        WorldForcesLevelScaling = 0x01,
        TransmatTeleport        = 0x04, // Causes player to transmat recall if this is sent before OnPlayerWorld (0x61)
        HoloCryptTeleport       = 0x08, // Causes holocrypt voice over if this is sent before OnPlayerWorld (0x61)
    }
}
