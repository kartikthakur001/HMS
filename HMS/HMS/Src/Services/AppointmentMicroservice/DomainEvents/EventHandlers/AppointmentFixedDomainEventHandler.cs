using AppointmentMicroservice.DomainEvents.Events;
using MediatR;
namespace AppointmentMicroservice.DomainEvents.EventHandlers
{
    // Placeholder: nothing raises AppointmentFixedDomainEvent yet. The previous body was
    // ordering code copied from another project (orders, buyers) that HMS doesn't have.
    // Add the real reaction to a fixed appointment here when the event is published.
    public class AppointmentFixedDomainEventHandler(ILogger<AppointmentFixedDomainEventHandler> logger)
        : INotificationHandler<AppointmentFixedDomainEvent>
    {
        public Task Handle(AppointmentFixedDomainEvent notification, CancellationToken cancellationToken)
        {
            logger.LogInformation("Appointment {AppointmentId} was fixed.", notification.Appointment.AppointmentID);
            return Task.CompletedTask;
        }
    }
}
