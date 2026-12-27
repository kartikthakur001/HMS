using Common.IntegrationEvents;
using MediatR;

namespace AppointmentMicroservice.Commands
{
	/// <summary>Cancels a booked appointment and queues the event that notifies the other party.</summary>
	public sealed class CancelAppointmentCommand : IRequest<CancelAppointmentResult>
	{
		public required Guid AppointmentId { get; init; }

		/// <summary>Set by the controller from the caller's role, never from the request body.</summary>
		public required CancelledBy CancelledBy { get; init; }

		public string? Note { get; init; }
	}

	public enum CancelAppointmentResult
	{
		Cancelled,
		AlreadyCancelled,
		NotFound,
		/// <summary>Past or in progress: only Booked or Waiting appointments can be cancelled.</summary>
		NotCancellable,
	}

	/// <summary>Body of POST Appointments/{id}/CancelAsync.</summary>
	public sealed class CancelAppointmentRequest
	{
		/// <summary>Optional, shown to the other party. At most 200 characters.</summary>
		public string? Note { get; init; }
	}
}
