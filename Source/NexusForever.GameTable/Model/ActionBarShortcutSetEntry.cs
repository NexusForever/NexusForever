using NexusForever.Game.Static.Spell;

namespace NexusForever.GameTable.Model
{
    public class ActionBarShortcutSetEntry
    {
        public uint Id;
        [GameTableFieldArray(12)]
        public ShortcutType[] ShortcutTypes;
        [GameTableFieldArray(12)]
        public uint[] ObjectIds;
    }
}
