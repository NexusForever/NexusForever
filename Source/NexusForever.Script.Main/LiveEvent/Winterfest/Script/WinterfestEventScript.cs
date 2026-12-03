using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.PublicEvent;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Main.LiveEvent.Winterfest.Script
{
    [ScriptFilterOwnerId(671)]
    public class WinterfestEventScript : IPublicEventScript, IOwnedScript<IPublicEvent>
    {
        private readonly IFactory<ISpellParameters> spellParameterFactory;

        public WinterfestEventScript(
            IFactory<ISpellParameters> spellParameterFactory)
        {
            this.spellParameterFactory = spellParameterFactory;
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> joins the public event.
        /// </summary>
        public void OnMemberJoin(IPlayer player)
        {
            CheckZoneSkybox(player);
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> leaves the public event.
        /// </summary>
        public void OnMemberLeave(IPlayer player)
        {
            CheckZoneSkybox(player);
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> who is participating in the public event changes zone.
        /// </summary>
        public void OnMemberChangeZone(IPlayer player)
        {
            CheckZoneSkybox(player);
        }

        private void CheckZoneSkybox(IPlayer player)
        {
            void UpdateSkybox(WorldZoneId zoneId, SpellId spellId)
            {
                ISpell spell = player.GetSpellBySpellId(spellId);
                if (!player.IsInZone(zoneId))
                {
                    spell?.Finish();
                    return;
                }

                if (spell != null)
                    return;

                ISpellParameters parameters = spellParameterFactory.Resolve();
                parameters.UserInitiatedSpellCast = false;
                player.CastSpell(spellId, parameters);
            }

            UpdateSkybox(WorldZoneId.Thayd, SpellId.SkyboxChangeThayd);
            UpdateSkybox(WorldZoneId.Illium, SpellId.SkyboxChangeIllium);
        }
    }
}
