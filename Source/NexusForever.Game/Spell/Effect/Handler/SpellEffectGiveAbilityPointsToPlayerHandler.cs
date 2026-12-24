using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Execute;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.GiveAbilityPointsToPlayer)]
    public class SpellEffectGiveAbilityPointsToPlayerHandler : ISpellEffectApplyHandler<ISpellEffectGiveAbilityPointsToPlayerData>
    {
        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        /// <remarks>
        /// The single shipped type 78 row (effect 169485 of spell 67478, <c>Ability Tier Point
        /// Unlock</c>) carries dataBits00 = 1, so one use is worth one point. The client has no
        /// dispatcher case for the type at all: the grant is entirely server side and the client
        /// learns of it from <c>ServerBonusAbilityPoints</c> and the fresh counts that follow, or
        /// from the same field of <c>ServerPlayerCreate</c> at login.
        ///
        /// The cap of 7 is enforced before the cast, by <c>Prerequisite</c> 28559 on the spell, so
        /// the use that would exceed it is refused with the item still in the player's hands and
        /// their pending cast answered. The clamp inside <c>GrantBonusAbilityPoints</c> is defence
        /// in depth for a route that has no such gate.
        /// </remarks>
        public SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectGiveAbilityPointsToPlayerData data)
        {
            if (target is not IPlayer player)
                return SpellEffectExecutionResult.Ok;

            player.SpellManager.GrantBonusAbilityPoints((int)data.AbilityPoints);

            return SpellEffectExecutionResult.Ok;
        }
    }
}
