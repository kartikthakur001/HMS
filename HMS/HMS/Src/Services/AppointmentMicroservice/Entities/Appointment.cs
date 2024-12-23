using Common.Enums;

namespace AppointmentMicroservice.Entities
{
	public class Appointment
	{
		public Guid AppointmentID { get; set; }
		public Guid PatientID { get; private set; }
		public string? PatientName { get; private set; }
		public Guid DoctorID { get; private set; }
		public string? DoctorName { get; private set; }
		public string? ReasonforVisit { get; private set; }
		public DateTime AppointmentDateTime { get; private set; }
		public Status Status { get; private set; }

		private Appointment()
		{
		}
		
		public Appointment(Guid PatientID, string PatientName, Guid DoctorID, string DoctorName, string ReasonforVisit, DateTime AppointmentDateTime, Status Status)
		{
			this.PatientID = PatientID;
			this.PatientName = PatientName;
			this.DoctorID = DoctorID;
			this.DoctorName = DoctorName;
			this.ReasonforVisit = ReasonforVisit;
			this.AppointmentDateTime = AppointmentDateTime;
			this.Status = Status;
		}

		public void Update(Guid PatientID, string PatientName, Guid DoctorID, string DoctorName, string ReasonforVisit, DateTime AppointmentDateTime, Status Status)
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
