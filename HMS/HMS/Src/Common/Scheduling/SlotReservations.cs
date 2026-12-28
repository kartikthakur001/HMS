namespace Common.Scheduling
{
	/// <summary>What the appointment named on a slot is doing with it now.</summary>
	public enum SlotHolderState
	{
		/// <summary>The appointment is live and still inside this slot.</summary>
		Holding,
		/// <summary>It was cancelled, marked not booked or moved to another slot.</summary>
		Released,
		/// <summary>No such appointment: it was deleted, or its booking is still being saved.</summary>
		Missing,
	}

	/// <summary>
	/// One live appointment per doctor slot, safe under concurrent requests. The slot remembers which appointment
	/// holds it, inside the doctor's document, and that write is conditional on the document not having changed.
	/// Nothing releases a hold: the next booking sees the holder no longer holds the slot and takes it over.
	/// </summary>
	public interface ISlotReservations
	{
		/// <returns>False when another appointment holds the slot or the slot no longer exists.</returns>
		Task<bool> TryHoldAsync(
			Guid doctorId,
			Guid scheduleId,
			Guid appointmentId,
			Func<Guid, CancellationToken, Task<SlotHolderState>> holderState,
			CancellationToken cancellationToken = default);
	}

	/// <summary>The requested slot already has a live appointment.</summary>
	public sealed class SlotTakenException : Exception
	{
		public const string PublicMessage = "That time is already booked. Pick another slot.";

		public SlotTakenException() : base(PublicMessage)
		{
		}
	}
}
