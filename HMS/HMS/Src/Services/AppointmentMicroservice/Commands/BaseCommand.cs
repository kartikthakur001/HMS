using System.Text.Json.Serialization;

namespace AppointmentMicroservice.Commands
{
	public class BaseCommand
	{
		/// <summary>
		/// Id of the record.
		/// </summary>
		[JsonIgnore]
		public Guid AppointmentID { get; protected set; }

		protected BaseCommand() { }

		public void SetId(Guid AppointmentId)
		{
			AppointmentID = AppointmentId;
		}
	}
}

