namespace Common.Scheduling
{
	/// <summary>What the appointment named on a hold is doing with it now.</summary>
	public enum SlotHolderState
	{
		/// <summary>The appointment is live and still at the held time.</summary>
		Holding,
		/// <summary>It was cancelled, marked not booked or moved to another time.</summary>
		Released,
		/// <summary>No such appointment: it was deleted, or its booking is still being saved.</summary>
		Missing,
	}

	/// <summary>The visit an appointment wants to take.</summary>
	public sealed record SlotRequest(Guid AppointmentId, Guid PatientId, DateTime StartsAt, int Minutes);

	public enum SlotHoldResult
	{
		Held,
		/// <summary>Another appointment holds that time, or the doctor no longer offers it.</summary>
		SlotTaken,
		/// <summary>The patient already holds a visit with this doctor that day.</summary>
		PatientAlreadyBooked,
	}

	/// <summary>
	/// Keeps live appointments from clashing, and a patient to one visit per doctor per day, under concurrent
	/// requests. Holds live inside the doctor's document, and that write is conditional on the document not having
	/// changed. Nothing releases a hold: a later booking sees its holder no longer holds the time and drops it.
	/// </summary>
	public interface ISlotReservations
	{
		/// <param name="holderState">Given a holding appointment's id and the time it held, says what it does now.</param>
		Task<SlotHoldResult> TryHoldAsync(
			Guid doctorId,
			SlotRequest request,
			Func<Guid, DateTime, CancellationToken, Task<SlotHolderState>> holderState,
			CancellationToken cancellationToken = default);
	}

	/// <summary>A booking the rules don't allow. The message is safe to show to the person booking.</summary>
	public class BookingRefusedException : Exception
	{
		public BookingRefusedException(string message) : base(message)
		{
		}
	}

	/// <summary>The requested time already has a live appointment.</summary>
	public sealed class SlotTakenException : BookingRefusedException
	{
		public const string PublicMessage = "That time is already booked. Pick another slot.";

		public SlotTakenException() : base(PublicMessage)
		{
		}
	}
}
