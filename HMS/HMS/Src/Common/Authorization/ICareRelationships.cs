namespace Common.Authorization
{
	/// <summary>
	/// Answers "is this patient one of this doctor's patients?": true when they have, or had, an appointment together.
	/// The Patient service uses it to limit doctors to their own patients; the Mono host implements it over appointments.
	/// </summary>
	public interface ICareRelationships
	{
		Task<bool> IsDoctorsPatientAsync(Guid doctorId, Guid patientId, CancellationToken cancellationToken = default);

		Task<IReadOnlySet<Guid>> GetPatientIdsForDoctorAsync(Guid doctorId, CancellationToken cancellationToken = default);
	}

	/// <summary>
	/// Doctor records whose login is disabled. They are hidden from doctor search and can't be booked
	/// until the admin re-enables the login.
	/// </summary>
	public interface IDisabledRecordLookup
	{
		Task<IReadOnlySet<Guid>> GetDisabledDoctorIdsAsync(CancellationToken cancellationToken = default);
	}
}
