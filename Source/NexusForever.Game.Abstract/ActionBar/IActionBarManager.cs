using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Abstract.ActionBar
{
    public interface IActionBarManager
    {
        void Initialise(IPlayer player);

        void SetActionBar(ShortcutSet shortcutSet, uint shortcutSetId, uint? associatedUnitId = null);

        void RemoveActionBar(ShortcutSet shortcutSet);

        IActionBar GetActionBar(ShortcutSet shortcutSet);
    }
}
