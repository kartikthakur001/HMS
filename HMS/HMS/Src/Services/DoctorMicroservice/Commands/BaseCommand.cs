using System.Text.Json.Serialization;

namespace DoctorMicroservice.Commands
{
	public class BaseCommand
	{
		/// <summary>
		/// Id of the record.
		/// </summary>
		[JsonIgnore]
		public Guid DoctorID { get; protected set; }

		public Guid ScheduleID { get; protected set; }

		protected BaseCommand() { }

		public void SetDoctorId(Guid DoctorId)
		{
			DoctorID = DoctorId;
		}
		public void SetScheduleId(Guid ScheduleId)
		{
			ScheduleID = ScheduleId;
		}
	}
}

