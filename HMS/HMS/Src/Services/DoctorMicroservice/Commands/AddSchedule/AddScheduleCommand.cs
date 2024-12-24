using MediatR;
using DoctorMicroservice.Entities;

namespace DoctorMicroservice.Commands
{
	public class AddScheduleCommand :BaseCommand, IRequest<ScheduleDto>
	{
		public string DoctorId { get; set; } = string.Empty;
		public DayOfWeek DayOfWeek { get; set; }
		public TimeOnly StartTime { get; set; }
		public TimeOnly EndTime { get; set; }
		public bool IsAvailable { get; set; }
	}
}
