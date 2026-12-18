using NexusForever.Game.Abstract.ActionBar;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Spell;

namespace NexusForever.WorldServer.Network.Message.Handler.Spell
{
    public class ClientGameCommandHandler : IMessageHandler<IWorldSession, ClientGameCommand>
    {
        #region Dependency Injection

        private readonly ISpellParameters spellParameters;

        public ClientGameCommandHandler(
            ISpellParameters spellParameters)
        {
            this.spellParameters = spellParameters;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientGameCommand gameCommand)
        {
            IActionBar actionBar = session.Player.ActionBarManager.GetActionBar((ShortcutSet)gameCommand.LimitedActionSetId);
            if (actionBar == null)
                return;

            // TODO: handle other types...
            ShortcutType shortcutType = actionBar.GetShortcutType(gameCommand.AbilityItemIndex);
            if (shortcutType is not ShortcutType.PlayerSpell)
                return;

            spellParameters.ClientSpellCastUniqueId = gameCommand.ClientSpellCastUniqueId;
            spellParameters.PrimaryTargetId         = gameCommand.TargetUnitId;
            spellParameters.TargetPosition          = gameCommand.TargetPosition;

            uint objectId = actionBar.GetObjectId(gameCommand.AbilityItemIndex);
            session.Player.CastSpell(objectId, spellParameters);
        }
    }
}
