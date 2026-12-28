using MediatR;
using Common.Enums;
using System.Text.Json.Serialization;

namespace AppointmentMicroservice.Commands
{
	public class UpsertAppointmentCommand : BaseCommand, IRequest<Guid>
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
		[JsonRequired]
		public DateTime AppointmentDateTime { get; set; }

		/// <summary>
		/// Visit length in minutes, 20 or 40. Left out, an appointment keeps its own length, or gets 20.
		/// </summary>
		public int? DurationMinutes { get; set; }

		/// <summary>
		/// the status of the appointment.
		/// </summary>
		public string Status { get; set; } = string.Empty;


		[JsonIgnore]
		public Status StatusType
		{
			get
			{
				return Enum.TryParse<Status>(Status, true, out var value) ? value : default;
			}
		}
	}

}
