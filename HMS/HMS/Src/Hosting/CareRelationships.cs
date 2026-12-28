using AppointmentMicroservice.Repository;
using AuthenticationMicroservice.Repository;
using Common.Authorization;

namespace Hms.Hosting
{
	/// <summary>
	/// A doctor's patients are those with any appointment with them, past or future, cancelled included.
	/// The appointment repository has no query by doctor, so this reads all appointments once per call:
	/// one call per doctor request to the patient endpoints.
	/// </summary>
	public class CareRelationships : ICareRelationships
	{
		private readonly IAppointmentRepository _appointments;

		public CareRelationships(IAppointmentRepository appointments)
		{
			_appointments = appointments;
		}

		public async Task<bool> IsDoctorsPatientAsync(Guid doctorId, Guid patientId, CancellationToken cancellationToken = default)
		{
			return (await GetPatientIdsForDoctorAsync(doctorId, cancellationToken)).Contains(patientId);
		}

		public async Task<IReadOnlySet<Guid>> GetPatientIdsForDoctorAsync(Guid doctorId, CancellationToken cancellationToken = default)
		{
			var appointments = await _appointments.GetAllAppointmentsAsync(cancellationToken);
			return (appointments ?? new List<AppointmentMicroservice.Entities.Appointment>())
				.Where(a => a.DoctorID == doctorId)
				.Select(a => a.PatientID)
				.ToHashSet();
		}
	}

	/// <summary>Doctor records whose login is disabled, read from the Authentication store.</summary>
	public class DisabledRecordLookup : IDisabledRecordLookup
	{
		private readonly IAuth _auth;

		public DisabledRecordLookup(IAuth auth)
		{
			_auth = auth;
		}

		public Task<IReadOnlySet<Guid>> GetDisabledDoctorIdsAsync(CancellationToken cancellationToken = default) => _auth.GetDisabledDoctorIds(cancellationToken);
	}
}
