using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Spell.Target
{
    public interface ISpellTargetInfo : INetworkBuildable<TargetInfo>
    {
        /// <summary>
        /// Return whether the <see cref="ISpellTargetInfo"/> has been finalised.
        /// </summary>
        /// <remarks>
        /// The target will be finalised when all effects are finialised.
        /// </remarks>
        bool IsFinalised { get; }

        public ISpellTargetInfoCollection Collection { get; }
        uint Guid { get; }
        SpellEffectTargetFlags Flags { get; }

        /// <summary>
        /// Initialise <see cref="ISpellTargetInfo"/> with supplied <see cref="ISpellTargetInfoCollection"/>, index and <see cref="ISpellTarget"/>.
        /// </summary>
        void Initialise(ISpellTargetInfoCollection collection, byte index, ISpellTarget target);

        /// <summary>
        /// Update the guid of the target after it was added to another map.
        /// </summary>
        void UpdateGuid(uint guid);

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        /// <remarks>
        /// Return information about the update in the supplied <see cref="ISpellTargetUpdateContext"/>.
        /// </remarks>
        void Update(ISpellTargetUpdateContext context);

        /// <summary>
        /// Return the <see cref="ISpellTargetEffectInfo"/> for the target which is for supplied <see cref="Spell4EffectsEntry"/>.
        /// </summary>
        ISpellTargetEffectInfo GetSpellTargetEffectInfo(Spell4EffectsEntry entry);

        IEnumerable<ISpellTargetEffectInfo> GetSpellTargetEffectInfos();

        /// <summary>
        /// Return any <see cref="ISpellTargetEffectInfo"/> for the target of the supplied <see cref="SpellEffectType"/>.
        /// </summary>
        IEnumerable<ISpellTargetEffectInfo> GetEffectsByType(SpellEffectType type);

        /// <summary>
        /// Add <see cref="ISpellTargetEffectInfo"/> to <see cref="ISpellTargetInfo"/>.
        /// </summary>
        void AddSpellTargetEffectInfo(ISpellTargetEffectInfo info);

        /// <summary>
        /// Finish all effects for the target.
        /// </summary>
        void Finish();

        /// <summary>
        /// Return the <see cref="IUnitEntity"/> for the target.
        /// </summary>
        /// <remarks>
        /// This will attempt to find the <see cref="IUnitEntity"/> from visible units of the caster. 
        /// </remarks>
        IUnitEntity GetTarget();
    }
}
