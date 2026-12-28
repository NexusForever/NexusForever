namespace NexusForever.Game.Static.Entity.Taxi
{
    [Flags]
    public enum TaxiNodeFlags
    {
        None           = 0x00,
        AlwaysUnlocked = 0x01,
        Hidden         = 0x02,
        LocalNetwork   = 0x04
    }
}
