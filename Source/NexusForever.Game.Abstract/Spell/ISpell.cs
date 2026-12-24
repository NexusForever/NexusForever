using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Spell
{
    public interface ISpell : IDisposable, IUpdate
    {
        CastMethod CastMethod { get; }

        ISpellParameters Parameters { get; }
        IUnitEntity Caster { get; }
        uint CastingId { get; }
        uint Spell4Id { get; }

        /// <summary>
        /// <see cref="Spell4Entry"/> of this <see cref="ISpell"/> with the spell modifications the caster had when it was initialised.
        /// </summary>
        Spell4Entry Entry { get; }

        byte Phase { get; }

        bool IsCasting { get; }
        bool IsFinished { get; }
        bool IsFailed { get; }
        bool IsWaiting { get; }


        /// <summary>
        /// Initialise <see cref="ISpell"/> with the supplied <see cref="IUnitEntity"/> and <see cref="ISpellParameters"/>.
        /// </summary>
        void Initialise(IUnitEntity caster, ISpellParameters parameters);

        /// <summary>
        /// Invoked each world tick, after Update() for this <see cref="ISpell"/>, with the delta since the previous tick occurred.
        /// </summary>
        void LateUpdate(double lastTick);

        /// <summary>
        /// Return <see cref="ISpellTargetInfo"/> for the supplied <see cref="IUnitEntity"/>.
        /// </summary>
        ISpellTargetInfo GetTarget(IUnitEntity entity);

        /// <summary>
        /// Begin cast, checking prerequisites before initiating.
        /// </summary>
        bool Cast();

        /// <summary>
        /// Cancel cast with supplied <see cref="CastResult"/>.
        /// </summary>
        void CancelCast(CastResult result);

        /// <summary>
        /// Finish this <see cref="ISpell"/> and end all effects associated with it.
        /// </summary>
        void Finish();

        /// <summary>
        /// Finish all effects of this <see cref="ISpell"/> on the supplied <see cref="IUnitEntity"/>, other targets are not changed.
        /// </summary>
        void FinishTarget(IUnitEntity entity);

        /// <summary>
        /// Finish all effects of this <see cref="ISpell"/> on every target except the caster.
        /// </summary>
        void FinishOtherTargets();

        /// <summary>
        /// Update the guid of the caster after it was added to another map.
        /// </summary>
        /// <remarks>
        /// Targets other than the caster are removed, they are still on the previous map.
        /// </remarks>
        void UpdateCasterGuid(uint previousGuid);

        bool IsMovingInterrupted();

        SpellInit BuildSpellInit();
    }
}
