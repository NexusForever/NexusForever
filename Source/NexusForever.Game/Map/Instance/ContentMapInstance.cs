using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Loot;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.Matching.Match;
using NexusForever.Game.Abstract.PublicEvent;
using NexusForever.Game.Static.Setting;
using NexusForever.Network.World.Message.Model;
using NexusForever.Script;
using NexusForever.Script.Template;

namespace NexusForever.Game.Map.Instance
{
    public class ContentMapInstance : MapInstance, IContentMapInstance
    {
        public WorldDifficulty Difficulty { get; private set; }
        public byte? PrimeLevel { get; private set; }
        public byte? ScalingLevel { get; private set; }

        /// <summary>
        /// Active <see cref="IMatch"/> for map.
        /// </summary>
        public IMatch Match { get; private set; }

        public override float? VisionRange { get; protected set; } = null;

        #region Dependency Injection

        protected readonly IScriptManager scriptManager;

        public ContentMapInstance(
            IEntityFactory entityFactory,
            IPublicEventManager publicEventManager,
            ILiveEventManager liveEventManager,
            IPlayerManager playerManager,
            ILootManager lootManager,
            IScriptManager scriptManager)
            : base(entityFactory, publicEventManager, liveEventManager, playerManager, lootManager)
        {
            this.scriptManager = scriptManager;
        }

        #endregion

        protected override void InitialiseScriptCollection()
        {
            scriptCollection = scriptManager.InitialiseOwnedCollection<IContentMapInstance>(this);
            scriptManager.InitialiseOwnedScripts<IContentMapInstance>(scriptCollection, Entry.Id);
        }

        protected override void OnUnload()
        {
            // the match and public events should already be cleaned up before unload
            // this is just a safety check for manual unloads
            if (Match != null)
            {
                Match.MatchFinish();
                // need to call cleanup right away since matches usually have a delay before they are cleaned up
                Match.MatchCleanup();
                Match = null;
            }

            PublicEventManager.Cleanup();
        }

        protected override IMapPosition GetPlayerReturnLocation(IPlayer player)
        {
            if (Match != null)
            {
                IMapPosition mapPosition = Match.GetReturnPosition(player.Identity);
                if (mapPosition != null)
                    return mapPosition;
            }

            // TODO: fallback to default return location
            // maybe recall position?

            return null;
        }

        protected override void OnAddToMap(IGridEntity entity)
        {
            base.OnAddToMap(entity);

            if (entity is IPlayer player)
                Match?.MatchEnter(player);
        }

        protected override void SendPacketsAfterAddToMap(IPlayer player)
        {
            WorldSettingFlags flags = WorldSettingFlags.None;
            if (ScalingLevel != null)
                flags |= WorldSettingFlags.WorldForcesLevelScaling;

            player.Session.EnqueueMessageEncrypted(new ServerInstanceSettings
            {
                Difficulty                     = Difficulty,
                PrimeLevel                     = PrimeLevel ?? 0,
                Flags                          = flags,
                ClientEntitySendUpdateInterval = clientEntitySendUpdateInterval
            });
        }

        protected override void OnRemoveFromMap(IGridEntity entity)
        {
            base.OnRemoveFromMap(entity);

            if (entity is IPlayer player)
                Match?.MatchExit(player, false);
        }

        /// <summary>
        /// Add <see cref="IMatch"/> for map.
        /// </summary>
        public void SetMatch(IMatch match)
        {
            if (Match != null)
                throw new InvalidOperationException();

            Match = match;
            Match.SetMap(this);
        }

        public void SetDifficulty(WorldDifficulty difficulty)
        {
            Difficulty = difficulty;
        }

        public void SetPrimeLevel(byte level)
        {
            if (PrimeLevel != null)
                throw new InvalidOperationException();

            PrimeLevel = level;
        }

        public void SetScalingLevel(byte level)
        {
            if (ScalingLevel != null)
                throw new InvalidOperationException();

            ScalingLevel = level;
        }

        /// <summary>
        /// Remove <see cref="IMatch"/> for map.
        /// </summary>
        public void RemoveMatch()
        {
            if (Match == null)
                throw new InvalidOperationException();

            Match = null;
        }

        /// <summary>
        /// Invoked when the <see cref="IMatch"/> for the map finishes.
        /// </summary>
        public void OnMatchFinish()
        {
            scriptCollection.Invoke<IContentMapScript>(s => s.OnMatchFinish());
        }
    }
}
