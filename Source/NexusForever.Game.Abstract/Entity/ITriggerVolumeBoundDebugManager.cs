using NexusForever.Game.Abstract.Volume;
using NexusForever.Network.Session;

namespace NexusForever.Game.Abstract.Entity
{
    public interface ITriggerVolumeBoundDebugManager
    {
        void Initialise(IGameSession session);

        void ClearDebugBounds();

        void UpdateDebugBounds(ITriggerVolumeBoundWorld triggerVolumeBoundWorld, (int x, int z)? cell);

        void OnEnterTriggerVolume(ITriggerVolume triggerVolume);

        void OnLeaveTriggerVolume(ITriggerVolume triggerVolume);
    }
}
