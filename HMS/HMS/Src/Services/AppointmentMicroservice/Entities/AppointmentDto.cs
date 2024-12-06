using AppointmentMicroservice.Entities;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace AppointmentMicroservice.Entities
{
	public class AppointmentDto
	{
		public Guid AppointmentID { get; set; }
		public Guid PatientID { get; set; }
		public Guid DoctorID { get; set; }
		public DateTime AppointmentDateTime { get; set; }
		public required Status Status { get; set; }
	}
}
