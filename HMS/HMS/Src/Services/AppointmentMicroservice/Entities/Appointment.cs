using System.Numerics;

namespace AppointmentMicroservice.Entities
{
	public class Appointment
	{
		public Guid AppointmentID { get; set; }
		public Guid  PatientID { get; set; }
		public Guid  DoctorID { get; set; }
		public DateTime AppointmentDateTime { get; set; }
		public Status Status { get; set; }

		public Appointment(Guid PatientID, Guid DoctorID, DateTime AppointmentDateTime, Status Status)
		{
			this.PatientID = PatientID;
			this.DoctorID = DoctorID;
			this.AppointmentDateTime = AppointmentDateTime;
			this.Status = Status;
		}

		public void Update(Guid PatientID, Guid DoctorID, DateTime AppointmentDateTime, Status Status)
		{
			this.PatientID = PatientID;
			this.DoctorID = DoctorID;
			this.AppointmentDateTime = AppointmentDateTime;
			this.Status = Status;
		}
	}
}
