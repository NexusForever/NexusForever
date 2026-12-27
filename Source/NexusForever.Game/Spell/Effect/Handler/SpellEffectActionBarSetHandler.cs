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
    [SpellEffectHandler(SpellEffectType.ActionBarSet)]
    public class SpellEffectActionBarSetHandler : ISpellEffectApplyHandler<ISpellEffectActionBarSetData>, ISpellEffectRemoveHandler<ISpellEffectActionBarSetData>
    {
        public SpellEffectExecutionResult Apply(ISpellEffectExecutorContext executorContext, IUnitEntity target, ISpellEffectActionBarSetData data)
        {
            if (target is not IPlayer player)
                return SpellEffectExecutionResult.PreventEffect;

            ShortcutSet? shortcutSet = GetShortcutSet(data.ActionBarType);
            if (shortcutSet == null)
                return SpellEffectExecutionResult.PreventEffect;

            player.ActionBarManager.SetActionBar(shortcutSet.Value, data.ActionBarShortcutSetId);

            return SpellEffectExecutionResult.Ok;
        }

        public void Remove(ISpell spell, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectActionBarSetData data)
        {
            if (target is not IPlayer player)
                return;

            ShortcutSet? shortcutSet = GetShortcutSet(data.ActionBarType);
            if (shortcutSet == null)
                return;

            player.ActionBarManager.RemoveActionBar(shortcutSet.Value);
        }

        private static ShortcutSet? GetShortcutSet(SpellEffectActionBarType type)
        {
            return type switch
            {
                SpellEffectActionBarType.FloatingSpellBar => ShortcutSet.FloatingSpellBar,
                SpellEffectActionBarType.VehicleBar       => ShortcutSet.VehicleBar,
                _ => null
            };
        }
    }
}
