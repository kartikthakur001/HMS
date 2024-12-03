using AppointmentMicroservice.Entities;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace AppointmentMicroservice.Entities
{
	public class AppointmentDto
	{
		public Guid AppointmentID { get; set; }
		public string PatientID { get; set; }
		public string DoctorID { get; set; }
		public DateTime AppointmentDateTime { get; set; }
		public required Status Status { get; set; }
	}
}
