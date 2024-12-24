using MediatR;

namespace DoctorMicroservice.Commands
{
    public class DeleteScheduleCommand  : IRequest
    {
        public Guid ScheduleId { get; set; }
        public Guid DoctorId { get; set; }
    }
}