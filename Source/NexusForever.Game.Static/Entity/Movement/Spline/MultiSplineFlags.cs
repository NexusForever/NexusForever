namespace NexusForever.Game.Static.Entity.Movement.Spline
{
    [Flags]
    public enum MultiSplineFlags : uint
    {
        None         = 0x00,
        TakeoffDelay = 0x01,
        Takeoff      = 0x02,
        Landing      = 0x04
    }
}
