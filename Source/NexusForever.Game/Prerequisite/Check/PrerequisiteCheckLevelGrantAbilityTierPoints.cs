using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Does the character's level grant ability tier points at all?
    /// </summary>
    /// <remarks>
    /// The client's handler reads neither the row's objectId nor its value: it looks the level up in
    /// <c>XpPerLevel</c> and tests whether that level grants any ability points, honouring comparison
    /// ids 1 and 2 only, as a membership test. A level with no row fails every comparison.
    ///
    /// The client evaluates it against a level its caller supplies, the level a level-up notice is
    /// about; the server has no such caller and reads the player's level.
    ///
    /// The one shipped row is referenced only by <c>LevelUpUnlock</c>, so nothing in NexusForever
    /// evaluates this check until a level-up-unlock feature exists.
    /// </remarks>
    [PrerequisiteCheck(PrerequisiteType.LevelGrantAbilityTierPoints)]
    public class PrerequisiteCheckLevelGrantAbilityTierPoints : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckLevelGrantAbilityTierPoints> log;
        private readonly IGameTableManager gameTableManager;

        public PrerequisiteCheckLevelGrantAbilityTierPoints(
            ILogger<PrerequisiteCheckLevelGrantAbilityTierPoints> log,
            IGameTableManager gameTableManager)
        {
            this.log              = log;
            this.gameTableManager = gameTableManager;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            XpPerLevelEntry entry = gameTableManager.XpPerLevel.GetEntry(player.Level);
            if (entry == null)
                return false;

            bool granted = entry.AbilityPointsPerLevel != 0u;

            // by raw comparison id, not by the enum names: this check is a membership test, so 1
            // means "grants points" and 2 means "does not", neither is the equality the names say.
            switch ((uint)comparison)
            {
                case 1u:
                    return granted;
                case 2u:
                    return !granted;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.LevelGrantAbilityTierPoints}!");
                    return false;
            }
        }
    }
}
