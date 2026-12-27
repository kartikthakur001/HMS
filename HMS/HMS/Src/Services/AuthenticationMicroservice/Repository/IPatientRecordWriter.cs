using Common.Enums;

namespace AuthenticationMicroservice.Repository
{
	/// <summary>The details a patient gives when signing up. The rest of the record is filled in later from their profile.</summary>
	public sealed record NewPatientRecord(string Name, string Email, DateOnly DateOfBirth, Gender Gender, string ContactNumber);

	/// <summary>
	/// Creates and removes patient records for self sign-up. Implemented in the Mono host, which can reach the Patient store,
	/// the same way <see cref="ILinkedRecordAnonymizer"/> is.
	/// </summary>
	public interface IPatientRecordWriter
	{
		/// <summary>Creates the record and returns its id.</summary>
		Task<Guid> CreateAsync(NewPatientRecord record, CancellationToken cancellationToken);

		/// <summary>Removes a record created by <see cref="CreateAsync"/> when the login for it could not be created.</summary>
		Task DeleteAsync(Guid patientId, CancellationToken cancellationToken);
	}
}
