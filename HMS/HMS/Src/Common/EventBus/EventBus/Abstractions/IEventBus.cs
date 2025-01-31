using Common.EventBus.EventBus.Events;
using static Common.EventBus.EventBus.Abstractions.IIntegrationEventHandler;

namespace Common.EventBus.EventBus.Abstractions
{
    public interface IEventBus
    {
        public interface IEventBus
        {
            void Publish(IntegrationEvent @event);

            void Subscribe<T, TH>()
                where T : IntegrationEvent
                where TH : IIntegrationEventHandler<T>;

            void SubscribeDynamic<TH>(string eventName)
                where TH : IDynamicIntegrationEventHandler;

            void UnsubscribeDynamic<TH>(string eventName)
                where TH : IDynamicIntegrationEventHandler;

            void Unsubscribe<T, TH>()
                where TH : IIntegrationEventHandler<T>
                where T : IntegrationEvent;
        }
    }
}