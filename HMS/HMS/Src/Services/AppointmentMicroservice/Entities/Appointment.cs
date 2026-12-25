using Common.Enums;

namespace AppointmentMicroservice.Entities
{
	public class Appointment
	{
		/// <summary>
		/// ID for the appointment.
		/// </summary>
		public Guid AppointmentID { get; set; }

		/// <summary>
		/// ID for the patient.
		/// </summary>
		public Guid PatientID { get; private set; }

		/// <summary>
		///  Name of the patient.
		/// </summary>
		public string? PatientName { get; private set; }

		/// <summary>
		/// ID for the doctor.
		/// </summary>
		public Guid DoctorID { get; private set; }

		/// <summary>
		///  Name of the doctor.
		/// </summary>
		public string? DoctorName { get; private set; }

		/// <summary>
		/// Reason for the visit.
		/// </summary>
		public string? ReasonforVisit { get; private set; }

		/// <summary>
		/// Date and time of the appointment.
		/// </summary>
		public DateTime AppointmentDateTime { get; private set; }

		/// <summary>
		/// Status of the appointment.
		/// </summary>
		public Status Status { get; private set; }

		/// <summary>
		/// Initializes a new instance of the Appointment class.
		/// </summary>
		private Appointment()
		{
		}
		/// <summary>
		/// Initializes a new instance of the Appointment class with the specified details.
		/// </summary>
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

		/// <summary>Replaces the stored patient name after the patient's account is purged. The ids stay, pointing at the anonymized record.</summary>
		public void AnonymizePatient(string placeholderName)
		{
			PatientName = placeholderName;
		}

		/// <summary>Replaces the stored doctor name after the doctor's account is purged.</summary>
		public void AnonymizeDoctor(string placeholderName)
		{
			DoctorName = placeholderName;
		}

		/// <summary>Marks an appointment that can no longer happen, keeping it on record.</summary>
		public void MarkNotBooked()
		{
			Status = Status.NotBooked;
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
