using System;
using System.Linq;
using System.Numerics;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Model.Item;

namespace NexusForever.WorldServer.Network.Message.Handler.Entity
{
    public class ClientEntityInteractionHandler : IMessageHandler<IWorldSession, ClientEntityInteract>
    {
        #region Dependency Injection

        private readonly ILogger<ClientEntityInteractionHandler> log;

        private readonly IAssetManager assetManager;

        public ClientEntityInteractionHandler(
            ILogger<ClientEntityInteractionHandler> log,
            IAssetManager assetManager)
        {
            this.log          = log;
            this.assetManager = assetManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientEntityInteract entityInteraction)
        {
            IWorldEntity entity = session.Player.GetVisible<IWorldEntity>(entityInteraction.UnitId);
            if (entity != null)
            {
                session.Player.QuestManager.ObjectiveUpdate(QuestObjectiveType.ActivateEntity, entity.CreatureId, 1u);
                session.Player.QuestManager.ObjectiveUpdate(QuestObjectiveType.TalkTo, entity.CreatureId, 1u);

                foreach (uint targetGroupId in assetManager.GetTargetGroupsForCreatureId(entity.CreatureId) ?? Enumerable.Empty<uint>())
                {
                    session.Player.QuestManager.ObjectiveUpdate(QuestObjectiveType.TalkToTargetGroup, targetGroupId, 1u);
                    entity.Map.PublicEventManager.UpdateObjective(session.Player, PublicEventObjectiveType.TalkTo, targetGroupId, 1);
                }
            }

            switch (entityInteraction.Type)
            {
                case InteractionType.TalkTo: // Quest NPC
                {
                    session.EnqueueMessageEncrypted(new ServerDialogStart
                    {
                        DialogUnitId = entityInteraction.UnitId
                    });
                    break;
                }
                case InteractionType.Vendor: // Handle Vendor
                    HandleVendor(session, entity);
                    break;
                case InteractionType.ContractBoard:
                    OpenContractBoard(session, entity);
                    break;
                case InteractionType.Mail: // "MailboxActivate"
                    var mailboxEntity = session.Player.Map.GetEntity<IMailboxEntity>(entityInteraction.UnitId);
                    break;
                case InteractionType.FlightPathSettler:
                case InteractionType.FlightPathNew:
                case InteractionType.FlightPath: // "InvokeTaxiWindow"
                    // talking to a taxi kiosk discovers its node, the client opens the taxi window itself
                    if (entity != null)
                        session.Player.TaxiManager.DiscoverTaxiNode(entity);
                    break;
                case InteractionType.HousingGuildBroker: // "HousingGuildNeighborhoodBrokerOpen"
                case InteractionType.ConvertItem:
                case InteractionType.ConvertRep: // "ResourceConversionOpen"
                case InteractionType.Trainer: // "ToggleAbilitiesWindow"
                case InteractionType.TradeskillTrainer: // "InvokeTradeskillTrainerWindow"
                case InteractionType.Shuttle: // "InvokeShuttlePrompt"
                case InteractionType.Mannequin: // "MannequinWindowOpen"
                case InteractionType.Bank: // "ShowBank"
                case InteractionType.SharedRealmBank: // "ShowRealmBank"
                case InteractionType.Dye: // "ShowDye"
                case InteractionType.GuildRegistrar: // "GuildRegistrarOpen"
                case InteractionType.WarPartyRegistrar: // "WarPartyRegistrarOpen"
                case InteractionType.GuildBank: // "GuildBankerOpen"
                case InteractionType.WarPartyBank: // "WarPartyBankerOpen"
                case InteractionType.CommodityMarketplace: // "ToggleMarketplaceWindow"
                case InteractionType.ItemAuctionhouse: // "ToggleAuctionWindow"
                case InteractionType.EngravingStation: // "TradeskillEngravingStationOpen"
                case InteractionType.HousingMannequin: // "HousingMannequinOpen"
                case InteractionType.CityDirections: // "CityDirectionsList"
                case InteractionType.CREDDExchange: // "ToggleCREDDExchangeWindow"
                case InteractionType.CommunityRegistrar: // "CommunityRegistrarOpen"
                case InteractionType.Barber: // "BarberOpen"
                case InteractionType.MasterCraftsman: // "MasterCraftsmanOpen"
                default:
                    log.LogWarning($"Received unhandled interaction event {entityInteraction.Type} from Entity {entityInteraction.UnitId}");
                    break;
            }
        }

        private static void OpenContractBoard(IWorldSession session, IWorldEntity entity)
        {
            if (entity is not { EntityId: > 0, Map: { } map, CreatureEntry.QuestIdGiven: { } quests } ||
                entity is INonPlayerEntity { IsAlive: false } || !quests.Any(questId => questId != 0u))
                return;

            IPlayer player = session.Player;
            if (player.InWorld && ReferenceEquals(player.Map, map)
                && entity.GetDispositionTo(player.Faction1) is Disposition.Neutral or Disposition.Friendly
                && Vector3.DistanceSquared(player.Position, entity.Position) <= 25f)
                session.EnqueueMessageEncrypted(new ServerDialogStart { DialogUnitId = entity.Guid });
        }

        private void HandleVendor(IWorldSession session, IWorldEntity worldEntity)
        {
            if (worldEntity is not INonPlayerEntity vendorEntity)
                throw new InvalidOperationException();

            if (vendorEntity.VendorInfo == null)
                throw new InvalidOperationException();

            session.Player.SelectedVendorInfo = vendorEntity.VendorInfo;

            ServerVendorItemsUpdated vendorItemsUpdated = vendorEntity.VendorInfo.Build();
            vendorItemsUpdated.VendorUnitId = vendorEntity.Guid;
            session.EnqueueMessageEncrypted(vendorItemsUpdated);
        }
    }
}
