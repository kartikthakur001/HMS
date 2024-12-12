using MediatR;
using DoctorMicroservice.Entities;
using System.Text.Json.Serialization;

namespace DoctorMicroservice.Commands
{
	public class AddScheduleCommand : IRequest<ScheduleDto?>
	{
		public required string DoctorID  { get; set; }
		public DayOfWeek DayOfWeek { get; set; }
		public TimeOnly StartTime { get; set; }
		public TimeOnly EndTime { get; set; }
		public bool IsAvailable { get; set; }
	}
}
