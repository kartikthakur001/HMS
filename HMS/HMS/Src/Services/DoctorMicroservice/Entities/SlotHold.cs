namespace DoctorMicroservice.Entities
{
	/// <summary>A visit an appointment has taken. See <see cref="Common.Scheduling.ISlotReservations"/>.</summary>
	public class SlotHold
	{
		public Guid AppointmentID { get; set; }
		public Guid PatientID { get; set; }
		public DateTime StartsAt { get; set; }
		public int Minutes { get; set; }
		public DateTime HeldSinceUtc { get; set; }
	}
}
