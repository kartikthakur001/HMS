using System.Numerics;

namespace AppointmentMicroservice.Entities
{
	public class Appointment
	{
		public Guid AppointmentID { get; set; }
		public string  PatientID { get; set; }
		public string  DoctorID { get; set; }
		public DateTime AppointmentDateTime { get; set; }
		public Status Status { get; set; }

		public Appointment(string PatientID, string DoctorID, DateTime AppointmentDateTime, Status Status)
		{
			this.PatientID = PatientID;
			this.DoctorID = DoctorID;
			this.AppointmentDateTime = AppointmentDateTime;
			this.Status = Status;
		}

		public void Update(string PatientID, string DoctorID, DateTime AppointmentDateTime, Status Status)
		{
			this.PatientID = PatientID;
			this.DoctorID = DoctorID;
			this.AppointmentDateTime = AppointmentDateTime;
			this.Status = Status;
		}
	}
}
