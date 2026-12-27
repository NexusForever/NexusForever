using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Abilities;

namespace NexusForever.Game.Abstract.ActionBar
{
    public interface IActionBar : INetworkBuildable<ServerShowActionBar>
    {
        ShortcutSet ShortcutSet { get; }
        ActionBarShortcutSetEntry Entry { get; }
        uint? AssociatedGuid { get; }

        void Initialise(ShortcutSet shortcutSet, ActionBarShortcutSetEntry entry, uint? associatedGuid);

        void Clear();

        ShortcutType GetShortcutType(byte index);

        uint GetObjectId(byte index);
    }
}
