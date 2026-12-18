using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell.Target
{
    public class SpellTarget : ISpellTarget
    {
        public IUnitEntity Entity { get; private set; }
        public SpellEffectTargetFlags Flags { get; set; }

        public void Initialise(IUnitEntity entity)
        {
            if (Entity != null)
                throw new InvalidOperationException("SpellTarget is already initialised!");

            Entity = entity;
        }
    }
}
