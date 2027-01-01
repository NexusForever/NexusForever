namespace NexusForever.Game.Static.Quest
{
    public enum TargetGroupType
    {
        CreatureIdGroup             = 1, // This is the majority of entries in TargetGroups TBL
        CreatureIdGroup2            = 2, // Any creature that isn't listed
        FactionIdGroup              = 3,
        NotFactionIdGroup           = 4, // This is used to say "Don't target this faction"
        PlayerRaceIdGroup           = 5,
        Unknown7                    = 7,
        Unknown9                    = 9,
        OtherTargetGroup            = 10, // Creature must be in all of the listed TargetGroups
        OtherTargetGroupCreatures   = 11, // Creature must be in any of the listed TargetGroups
        CreatureRaceIdGroup         = 12, // This targets the Creature2Entry.RaceId
        Unknown13                   = 13
    }
}
