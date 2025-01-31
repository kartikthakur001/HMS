using Common.EventBus.EventBus.Events;

namespace AppointmentMicroservice.IntegrationEvents.Events
{
    public interface IAppointmentFixedIntegrationEventService
    {
        Task PublishEventsThroughEventBusAsync(Guid transactionId);
        Task AddAndSaveEventAsync(IntegrationEvent evt);
    }
}