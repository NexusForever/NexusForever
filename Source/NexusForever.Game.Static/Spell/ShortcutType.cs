namespace NexusForever.Game.Static.Spell
{
    public enum ShortcutType
    {
        None           = 0,
        BagItem        = 1, // DDBagItem
        Macro          = 2, // DDMacro
        GameCommand    = 3, // DDGameCommand
        SpellbookItem  = 4, // DDSpellbookItem
        PlayerSpell    = 6,
        VehicleSpell   = 7,
        UnitSpell      = 10,
        UnitPetCommand = 11,
        PetCommand     = 12,
        // A spell shortcut with no spellbook entry and no inventory backing: the object id is a
        // Spell4Base id, and the shipped content behind it is mounts, vanity pets, vehicles and
        // housing spells. The name is ours; the client publishes no enum member for it.
        Spell          = 13,
    }
}
