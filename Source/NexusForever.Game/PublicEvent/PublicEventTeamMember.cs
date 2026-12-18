using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.PublicEvent;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Network.World.Message.Model.Shared;

namespace NexusForever.Game.PublicEvent
{
    public class PublicEventTeamMember : IPublicEventTeamMember
    {
        public uint Guid { get; private set; }
        public Abstract.Identity Identity { get; private set; }

        private Static.Entity.Class @class;
        private Static.PlayerPath.Path path;

        private readonly IPublicEventStats stats = new PublicEventStats();

        #region Dependency Injection

        private readonly ILogger<PublicEventTeamMember> log;

        public PublicEventTeamMember(
            ILogger<PublicEventTeamMember> log)
        {
            this.log = log;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="PublicEventTeamMember"/> with <see cref="IPlayer"/>.
        /// </summary>
        public void Initialise(IPlayer player)
        {
            if (Identity != null)
                throw new InvalidOperationException();

            Identity = player.Identity;
            @class   = player.Class;
            path     = player.Path;

            log.LogTrace($"Initialised public event team member {Identity} with class {@class} and path {path}.");
        }

        /// <summary>
        /// Update <see cref="PublicEventStat"/> with supplied value.
        /// </summary>
        public void UpdateStat(PublicEventStat stat, uint value)
        {
            stats.UpdateStat(stat, value);
            log.LogTrace($"Updated public event team member {Identity} stat {stat} to {value}.");
        }

        /// <summary>
        /// Update custom stat with supplied value.
        /// </summary>
        public void UpdateCustomStat(uint index, uint value)
        {
            stats.UpdateCustomStat(index, value);
            log.LogTrace($"Updated public event team member {Identity} custom stat {index} to {value}.");
        }

        /// <summary>
        /// Build <see cref="Network.World.Message.Model.Shared.PublicEventStats"/> for <see cref="IPublicEventTeamMember"/>.
        /// </summary>
        public Network.World.Message.Model.Shared.PublicEventStats BuildStats()
        {
            return stats.Build();
        }

        /// <summary>
        /// Build <see cref="PublicEventParticipantStats"/> for <see cref="IPublicEventTeamMember"/>.
        /// </summary>
        public PublicEventParticipantStats BuildParticipantStats()
        {
            return new PublicEventParticipantStats
            {
                UnitId = Guid,
                Player = Identity.ToNetworkIdentity(),
                Class  = @class,
                Path   = path,
                Stats  = BuildStats()
            };
        }
    }
}
