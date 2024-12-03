using System.Text.Json.Serialization;

namespace PatientMicroservice.Commands
{
	public class BaseCommand
	{
		/// <summary>
		/// Id of the record.
		/// </summary>
		[JsonIgnore]
		public Guid PatientID { get; protected set; }

		protected BaseCommand() { }

		public void SetId(Guid PatientId)
		{
			PatientID = PatientId;
		}
	}
}

