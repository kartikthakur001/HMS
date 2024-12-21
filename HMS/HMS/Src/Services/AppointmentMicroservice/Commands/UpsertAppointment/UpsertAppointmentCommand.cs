using MediatR;
using AppointmentMicroservice.Entities;
using Common.Enums;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommand : BaseCommand, IRequest<AppointmentDto>
	{
		public required Guid PatientID { get; set; }
		public required Guid DoctorID { get; set; }
		public required string ReasonforVisit { get; set; }
		public DateTime AppointmentDateTime { get; set; }
		public Status Status { get; set; }
	}
}
