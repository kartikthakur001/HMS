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

		protected BaseCommand() { }

		public void SetId(Guid DoctorId)
		{
			DoctorID = DoctorId;
		}
	}
}

