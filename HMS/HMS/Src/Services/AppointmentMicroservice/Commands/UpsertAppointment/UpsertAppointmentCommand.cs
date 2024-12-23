using MediatR;
using AppointmentMicroservice.Entities;
using Common.Enums;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommand : BaseCommand, IRequest<AppointmentDto>
	{
		/// <summary>
		/// ID of the appointment.
		/// </summary>
		public required Guid PatientID { get; set; }

		/// <summary>
		/// ID of the doctor.
		/// </summary>
		public required Guid DoctorID { get; set; }

		/// <summary>
		/// reason for the visit.
		/// </summary>
		public required string ReasonforVisit { get; set; }

		/// <summary>
		/// the date and time of the appointment.
		/// </summary>
		public DateTime AppointmentDateTime { get; set; }

		/// <summary>
		/// the status of the appointment.
		/// </summary>
		public Status Status { get; set; }
	}

}
