using MediatR;
using DoctorMicroservice.Entities;

namespace DoctorMicroservice.Commands
{
	public class UpsertScheduleCommand :BaseCommand, IRequest<ScheduleDto>
	{
		public Guid DoctorId { get; set; } = Guid.Empty;
		public DayOfWeek DayOfWeek { get; set; }
		public TimeOnly StartTime { get; set; }
		public TimeOnly EndTime { get; set; }
		public bool IsAvailable { get; set; }
	}
}
