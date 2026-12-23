using NexusForever.Game.Abstract.Entity;

namespace NexusForever.Game.Abstract.Spell.Target.Implicit
{
    public interface ISpellTargetImplicitSearcher
    {
        void Initialise(ISpell spell);

        void SelectTargets(List<ISpellTargetImplicit> implicitTargets);
    }
}
