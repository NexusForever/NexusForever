using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.InTriggerVolume)]
    public class PrerequisiteCheckInTriggerVolume : IPrerequisiteCheck
    {
        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return player.TriggerVolumeBoundManager.InTriggerVolume(value);
                case PrerequisiteComparison.NotEqual:
                    return !player.TriggerVolumeBoundManager.InTriggerVolume(value);
                default:
                    return false;
            }
        }
    }
}
