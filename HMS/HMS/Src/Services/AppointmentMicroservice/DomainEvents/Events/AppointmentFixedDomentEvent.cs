using AppointmentMicroservice.Entities;
using MediatR;

namespace AppointmentMicroservice.DomainEvents.Events
{
    public class AppointmentFixedDomainEvent(Appointment appointment) : INotification
    {
        public Appointment Appointment { get; } = appointment;
    }
}