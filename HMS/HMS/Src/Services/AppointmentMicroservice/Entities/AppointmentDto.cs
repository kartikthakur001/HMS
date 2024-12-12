using AppointmentMicroservice.Entities;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AppointmentMicroservice.Entities
{
	public class AppointmentDto
	{
		public Guid AppointmentID { get; set; }
		public Guid  PatientID { get; init; }
		public string  PatientName { get; init; } = string.Empty;
		public Guid  DoctorID { get; init; }
		public string  DoctorName { get; init; } = string.Empty;
		public string ReasonforVisit { get; init; } = string.Empty;
		public DateTime AppointmentDateTime { get; init; }

		[JsonConverter(typeof(JsonStringEnumConverter))]
		public required Status Status { get; init; }
	}
}
