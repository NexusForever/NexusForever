using System.Numerics;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Shared;

namespace NexusForever.Game.Abstract.Spell
{
    public interface IInitialPosition : INetworkBuildable<InitialPosition>
    {
        uint Guid { get; }
        SpellEffectTargetFlags TargetFlags { get; }
        Vector3 Position { get; }
        float Yaw { get; }
        uint RelativeToGuid { get; }

        void Initialise(ISpellTarget spellTarget);
    }
}
