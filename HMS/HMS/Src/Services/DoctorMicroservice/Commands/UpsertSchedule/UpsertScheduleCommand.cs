using System.Text.Json.Serialization;
using MediatR;
using DoctorMicroservice.Entities;

namespace DoctorMicroservice.Commands
{
	public class UpsertScheduleCommand : BaseCommand, IRequest<ScheduleDto>
	{
		public Guid DoctorId { get; set; } = Guid.Empty;
		[JsonRequired]
		public DateOnly Date { get; set; }
		[JsonRequired]
		public TimeOnly StartTime { get; set; }
		[JsonRequired]
		public TimeOnly EndTime { get; set; }
		[JsonRequired]
		public bool IsAvailable { get; set; }
	}
}
