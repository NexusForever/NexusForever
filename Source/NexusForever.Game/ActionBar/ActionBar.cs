using NexusForever.Game.Abstract.ActionBar;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Abilities;

namespace NexusForever.Game.ActionBar
{
    public class ActionBar : IActionBar
    {
        public ShortcutSet ShortcutSet { get; private set; }
        public ActionBarShortcutSetEntry Entry { get; private set; }
        public uint? AssociatedGuid { get; private set; }

        public void Initialise(ShortcutSet shortcutSet, ActionBarShortcutSetEntry entry, uint? associatedGuid)
        {
            if (Entry != null)
                throw new InvalidOperationException("ActionBar is already initialised!");

            ShortcutSet    = shortcutSet;
            Entry          = entry;
            AssociatedGuid = associatedGuid;
        }

        public void Clear()
        {
            Entry          = null;
            AssociatedGuid = null;
        }

        public ShortcutType GetShortcutType(byte index)
        {
            if (index >= Entry.ShortcutTypes.Length)
                return ShortcutType.None;

            return Entry.ShortcutTypes[index];
        }

        public uint GetObjectId(byte index)
        {
            if (index >= Entry.ShortcutTypes.Length)
                return 0u;

            return Entry.ObjectIds[index];
        }

        public ServerShowActionBar Build()
        {
            return new ServerShowActionBar
            {
                ShortcutSet            = ShortcutSet,
                ActionBarShortcutSetId = (ushort)Entry.Id,
                AssociatedUnitId       = AssociatedGuid ?? 0u
            };
        }
    }
}
