using System.Text.Json.Serialization;
using Common.Enums;
using Common.EventBus;
using Common.EventBus.Outbox;
using Common.IntegrationEvents;

namespace AppointmentMicroservice.Entities
{
	public class Appointment : IHasOutbox
	{
		private readonly List<OutboxEvent> _pendingEvents = new();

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

		/// <summary>How long the visit takes. Null on appointments saved before visits had a length.</summary>
		[JsonInclude] // The repository's Redis cache round-trips this class with System.Text.Json.
		public int? DurationMinutes { get; private set; }

		/// <summary>The doctor's price in rupees when this was booked. Null if none was set.</summary>
		[JsonInclude] // The repository's Redis cache round-trips this class with System.Text.Json.
		public decimal? Fee { get; private set; }

		/// <summary>Who cancelled, when status is Cancelled.</summary>
		[JsonInclude] // The repository's Redis cache round-trips this class with System.Text.Json.
		public CancelledBy? CancelledBy { get; private set; }

		/// <summary>When it was cancelled (UTC), when status is Cancelled.</summary>
		[JsonInclude] // The repository's Redis cache round-trips this class with System.Text.Json.
		public DateTime? CancelledAtUtc { get; private set; }

		/// <summary>Optional note from whoever cancelled.</summary>
		[JsonInclude] // The repository's Redis cache round-trips this class with System.Text.Json.
		public string? CancellationNote { get; private set; }

		/// <summary>Events raised by this appointment and not yet published. Saved in this document: see <see cref="OutboxEvent"/>.</summary>
		[JsonIgnore] // Never cached: only the database copy of the outbox counts.
		public IReadOnlyList<OutboxEvent> PendingEvents => _pendingEvents;

		[JsonIgnore]
		public bool HasPendingEvents { get; private set; }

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

		/// <summary>Only an appointment that hasn't happened yet can be cancelled.</summary>
		public bool CanBeCancelled => Status is Status.Booked or Status.Waiting;

		/// <summary>A cancelled or not-booked appointment leaves its time free.</summary>
		public bool TakesTime => Status is not (Status.Cancelled or Status.NotBooked);

		public void SetDuration(int minutes)
		{
			DurationMinutes = minutes;
		}

		public void SetFee(decimal? fee)
		{
			Fee = fee;
		}

		/// <summary>
		/// Cancels the appointment, keeping it on record, and raises <see cref="AppointmentCancelledIntegrationEvent"/>
		/// in the same document. Returns false, raising nothing, when it was already cancelled, so a repeated request is harmless.
		/// </summary>
		/// <exception cref="InvalidOperationException">The appointment is past or in progress (see <see cref="CanBeCancelled"/>).</exception>
		public bool Cancel(CancelledBy cancelledBy, string? note, DateTime nowUtc)
		{
			if (Status == Status.Cancelled)
			{
				return false;
			}

			if (!CanBeCancelled)
			{
				throw new InvalidOperationException($"An appointment with status {Status} can't be cancelled.");
			}

			Status = Status.Cancelled;
			CancelledBy = cancelledBy;
			CancelledAtUtc = nowUtc;
			CancellationNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

			Raise(new AppointmentCancelledIntegrationEvent
			{
				OccurredAtUtc = nowUtc,
				AppointmentId = AppointmentID,
				PatientId = PatientID,
				DoctorId = DoctorID,
				PatientName = PatientName ?? "",
				DoctorName = DoctorName ?? "",
				AppointmentDateTime = AppointmentDateTime,
				CancelledBy = cancelledBy,
				Note = CancellationNote,
			});
			return true;
		}

		public void MarkPublished(Guid eventId)
		{
			_pendingEvents.RemoveAll(pending => pending.Id == eventId);
			HasPendingEvents = _pendingEvents.Count > 0;
		}

		private void Raise(IntegrationEvent integrationEvent)
		{
			_pendingEvents.Add(new OutboxEvent(EventEnvelope.From(integrationEvent)));
			HasPendingEvents = true;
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
