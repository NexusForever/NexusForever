using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.PublicEventMember)]
    public class PrerequisiteCheckPublicEventMember : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckGender> log;

        public PrerequisiteCheckPublicEventMember(
            ILogger<PrerequisiteCheckGender> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            switch (comparison)
            {
                case PrerequisiteComparison.NotEqual:
                    return !player.Map.PublicEventManager.HasEvent(player.Identity, objectId);
                case PrerequisiteComparison.Equal:
                    return player.Map.PublicEventManager.HasEvent(player.Identity, objectId);
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.PublicEventMember}!");
                    return false;
            }
        }
    }
}
