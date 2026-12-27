using System.Text.Json.Serialization;
using Common.EventBus;

namespace Common.IntegrationEvents
{
	/// <summary>Who cancelled an appointment. The other party is the one to notify.</summary>
	[JsonConverter(typeof(JsonStringEnumConverter<CancelledBy>))]
	public enum CancelledBy
	{
		Patient = 1,
		Doctor = 2,
	}

	/// <summary>
	/// Published by the Appointment service when a booked appointment is cancelled. The Patient service tells the
	/// patient when the doctor cancelled; the Doctor service tells the doctor when the patient cancelled.
	/// The payload passes through the broker, so it carries names and the time but never the reason for the visit.
	/// </summary>
	public sealed record AppointmentCancelledIntegrationEvent : IntegrationEvent
	{
		public required Guid AppointmentId { get; init; }

		public required Guid PatientId { get; init; }

		public required Guid DoctorId { get; init; }

		public string PatientName { get; init; } = "";

		public string DoctorName { get; init; } = "";

		public required DateTime AppointmentDateTime { get; init; }

		public required CancelledBy CancelledBy { get; init; }

		/// <summary>Optional note from whoever cancelled, at most 200 characters.</summary>
		public string? Note { get; init; }
	}
}
