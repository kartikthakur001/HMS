using MediatR;
using AppointmentMicroservice.Entities;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommand : BaseCommand, IRequest<AppointmentDto>
	{
		public string PatientID { get; set; }
		public string DoctorID { get; set; }
		public DateTime AppointmentDateTime { get; set; }
		public Status Status { get; set; }
	}
}
