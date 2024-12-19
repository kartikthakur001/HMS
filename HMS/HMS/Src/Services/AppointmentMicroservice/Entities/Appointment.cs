using System.Numerics;
using System.Text.Json.Serialization;

namespace AppointmentMicroservice.Entities
{
	public class Appointment
	{
		public Guid AppointmentID { get; set; }
		public Guid  PatientID { get; set; }
		public string?  PatientName { get; set; }
		public Guid  DoctorID { get; set; }
		public string?  DoctorName { get; set; }
		public string? ReasonforVisit { get; set; }
		public DateTime AppointmentDateTime { get; set; }
		public Status Status { get; set; }
		public Appointment()
		{	
		}
		public Appointment(Guid PatientID,string  PatientName, Guid DoctorID,string  DoctorName,string ReasonforVisit, DateTime AppointmentDateTime, Status Status)
		{
			this.PatientID = PatientID;
			this.PatientName = PatientName;
			this.DoctorID = DoctorID;
			this.DoctorName = DoctorName;
			this.ReasonforVisit = ReasonforVisit;
			this.AppointmentDateTime = AppointmentDateTime;
			this.Status = Status;
		}

		public void Update(Guid PatientID,string  PatientName, Guid DoctorID,string  DoctorName,string ReasonforVisit, DateTime AppointmentDateTime, Status Status)
		{
			this.PatientID = PatientID;
			this.PatientName = PatientName;
			this.DoctorID = DoctorID;
			this.DoctorName = DoctorName;
			this.ReasonforVisit = ReasonforVisit;
			this.AppointmentDateTime = AppointmentDateTime;
			this.Status = Status;
		}
	}
}
