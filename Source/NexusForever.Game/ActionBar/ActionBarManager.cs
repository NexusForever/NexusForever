using NexusForever.Game.Abstract.ActionBar;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.ActionBar
{
    public class ActionBarManager : IActionBarManager
    {
        private IPlayer owner;
        private readonly Dictionary<ShortcutSet, IActionBar> actionBars = [];

        #region Dependency Injeciton

        private readonly IFactory<IActionBar> actionBarFactory;
        private readonly IGameTableManager gameTableManager;

        public ActionBarManager(
            IFactory<IActionBar> actionBarFactory,
            IGameTableManager gameTableManager)
        {
            this.actionBarFactory = actionBarFactory;
            this.gameTableManager = gameTableManager;
        }

        #endregion

        public void Initialise(IPlayer player)
        {
            if (owner != null)
                throw new InvalidOperationException("ActionBarManager is already initialised!");

            owner = player;
        }

        public void SetActionBar(ShortcutSet shortcutSet, uint shortcutSetId, uint? associatedGuid = null)
        {
            IActionBar actionBar = GetActionBar(shortcutSet);
            if (actionBar != null)
                return;

            ActionBarShortcutSetEntry entry = gameTableManager.ActionBarShortcutSet.GetEntry(shortcutSetId);
            if (entry == null)
                return;

            actionBar = actionBarFactory.Resolve();
            actionBar.Initialise(shortcutSet, entry, associatedGuid);
            actionBars.Add(shortcutSet, actionBar);

            owner.Session.EnqueueMessageEncrypted(actionBar.Build());
        }

        public void RemoveActionBar(ShortcutSet shortcutSet)
        {
            IActionBar actionBar = GetActionBar(shortcutSet);
            if (actionBar == null)
                return;

            actionBar.Clear();
            owner.Session.EnqueueMessageEncrypted(actionBar.Build());

            actionBars.Remove(shortcutSet);
        }

        public IActionBar GetActionBar(ShortcutSet shortcutSet)
        {
            return actionBars.TryGetValue(shortcutSet, out IActionBar actionBar) ? actionBar : null;
        }
    }
}
