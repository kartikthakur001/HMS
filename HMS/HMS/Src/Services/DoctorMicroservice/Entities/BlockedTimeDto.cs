namespace DoctorMicroservice.Entities
{
	public class BlockedTimeDto
	{
		public Guid BlockedTimeID { get; init; }
		public DateOnly Date { get; init; }
		public TimeOnly? StartTime { get; init; }
		public TimeOnly? EndTime { get; init; }
	}
}
