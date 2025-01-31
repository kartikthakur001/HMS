using Common.EventBus.EventBus.Events;

namespace Common.EventBus.EventBus.Abstractions
{
    public interface IIntegrationEventHandler
    {
        public interface IIntegrationEventHandler<in TIntegrationEvent> : IIntegrationEventHandler
       where TIntegrationEvent : IntegrationEvent
        {
            Task Handle(TIntegrationEvent @event);
        }

        public interface IIntegrationEventHandler
        {
        }
    }
}