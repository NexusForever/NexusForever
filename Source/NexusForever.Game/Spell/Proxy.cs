using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Event;
using NexusForever.Game.Prerequisite;
using NexusForever.Game.Spell.Event;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell
{
    public class Proxy : IProxy
    {
        public IUnitEntity Target { get; }
        public ISpellEffectProxyData Data { get; }
        public ISpell ParentSpell { get; }
        public bool CanCast { get; private set; } = false;

        private ISpellParameters proxyParameters;

        public Proxy(IUnitEntity target, ISpellEffectProxyData data, ISpell parentSpell)
        {
            Target = target;
            Data = data;
            ParentSpell = parentSpell;

            proxyParameters = new SpellParameters
            {
                ParentSpellInfo = parentSpell.Parameters.SpellInfo,
                RootSpellInfo = parentSpell.Parameters.RootSpellInfo,
                PrimaryTargetId = Target.Guid,
                UserInitiatedSpellCast = parentSpell.Parameters.UserInitiatedSpellCast,
                IsProxy = true,
                ItemInfo = parentSpell.Parameters.ItemInfo
            };
        }

        public void Evaluate()
        {
            if (Target is not IPlayer)
                CanCast = true;

            if (Data.PrerequisiteId == 0)
                CanCast = true;

            if (CanCast)
                return;

            if (PrerequisiteManager.Instance.Meets(Target as IPlayer, Data.PrerequisiteId))
                CanCast = true;
        }

        public void Cast(IUnitEntity caster, ISpellEventCollection events)
        {
            if (!CanCast)
                return;

            if (ParentSpell.CastMethod == CastMethod.Aura && Data.Entry.TickTime > 0)
            {
                caster.CastSpell(Data.PeriodicSpellId, proxyParameters);
                return;
            }

            if (Data.Entry.TickTime > 0)
            {
                double tickTime = Data.Entry.TickTime;
                if (Data.Entry.DurationTime > 0)
                {
                    for (int i = 1; i >= Data.Entry.DurationTime / tickTime; i++)
                    {
                        events.EnqueueEvent(new SpellEvent(tickTime * i / 1000d, () =>
                        {
                            caster.CastSpell(Data.PeriodicSpellId, proxyParameters);
                        }));
                    }
                }
                else
                    events.EnqueueEvent(TickingEvent(tickTime, () =>
                    {
                        caster.CastSpell(Data.PeriodicSpellId, proxyParameters);
                    }));
            }
            else
                caster.CastSpell(Data.SpellId, proxyParameters);
        }

        private SpellEvent TickingEvent(double tickTime, Action action)
        {
            return new SpellEvent(tickTime / 1000d, () =>
            {
                action.Invoke();
                TickingEvent(tickTime, action);
            });
        }
    }
}