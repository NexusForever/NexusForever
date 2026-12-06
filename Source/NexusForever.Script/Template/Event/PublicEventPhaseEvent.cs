using NexusForever.Game.Abstract.PublicEvent;

namespace NexusForever.Script.Template.Event
{
    public class PublicEventPhaseEvent<T> : IScriptEvent where T : Enum
    {
        private IPublicEvent publicEvent;
        private T phase;

        public void Initialise(IPublicEvent publicEvent, T phase)
        {
            this.publicEvent = publicEvent;
            this.phase       = phase;
        }

        public void Invoke()
        {
            publicEvent.SetPhase(phase);
        }
    }
}
