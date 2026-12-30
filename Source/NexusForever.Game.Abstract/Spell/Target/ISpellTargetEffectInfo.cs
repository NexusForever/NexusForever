using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Spell.Target
{
    public interface ISpellTargetEffectInfo : INetworkBuildable<EffectInfo>
    {
        /// <summary>
        /// Return whether the <see cref="ISpellTargetEffectInfo"/> has been finalised.
        /// </summary>
        /// <remarks>
        /// The effect will be finalised when the duration expires or the effect is prematurely finished.
        /// </remarks>
        bool IsFinalised { get; }

        ISpellTargetInfo Target { get; }
        uint EffectId { get; }
        Spell4EffectsEntry Entry { get; }
        IDamageDescription Damage { get; }
        TimeSpan? Delay { get; }
        TimeSpan? Duration { get; }

        /// <summary>
        /// Initialise <see cref="ISpellTargetEffectInfo"/> with supplied <see cref="ISpellTargetInfo"/> and <see cref="Spell4EffectsEntry"/>.
        /// </summary>
        /// <remarks>
        /// This will also invoke the <see cref="ISpellEffectApplyHandler"/> for the effect type if it exists.
        /// </remarks>
        void Initialise(ISpellTargetInfo target, Spell4EffectsEntry entry, TimeSpan? delay);

        void Update(ISpellTargetUpdateContext context);

        /// <summary>
        /// Return the <see cref="CombatResult"/> a delayed effect was cast with and clear it.
        /// </summary>
        /// <remarks>
        /// Only the first execution of a delayed effect uses it, this returns null for every later tick.
        /// </remarks>
        CombatResult? TakeCombatResult();

        /// <summary>
        /// Execute the effect.
        /// </summary>
        /// <remarks>
        /// This will also invoke the <see cref="ISpellEffectApplyHandler"/> for the effect type if it exists.
        /// </remarks>
        SpellEffectExecutionResult Execute(ISpellEffectExecutorContext executorContext);

        /// <summary>
        /// Finish the effect.
        /// </summary>
        /// <remarks>
        /// This will also invoke the <see cref="ISpellEffectRemoveHandler"/> for the effect type if it exists.
        /// </remarks>
        void Finish();

        /// <summary>
        /// Add damage to the effect.
        /// </summary>
        void AddDamage(IDamageDescription damage);

        /// <summary>
        /// Set the effect duration.
        /// </summary>
        /// <remarks>
        /// This will overwrite the default duration.
        /// </remarks>
        void SetDuration(TimeSpan? timeSpan);


        void ResetTick();
    }
}
