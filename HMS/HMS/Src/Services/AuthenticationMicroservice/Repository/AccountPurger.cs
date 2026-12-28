using AuthenticationMicroservice.Entities;

namespace AuthenticationMicroservice.Repository
{
	/// <summary>
	/// Anonymizes the patient or doctor record linked to a login that is being purged, and the appointments
	/// that name it. Implemented in the Mono host, which can reach the Patient, Doctor and Appointment stores.
	/// </summary>
	public interface ILinkedRecordAnonymizer
	{
		Task AnonymizePatientAsync(Guid patientId, CancellationToken cancellationToken);

		Task AnonymizeDoctorAsync(Guid doctorId, CancellationToken cancellationToken);
	}

	/// <summary>
	/// Permanently removes logins that have stayed disabled for the grace period: anonymizes the linked
	/// record and its appointments (keeping the clinical and appointment history), then deletes the login.
	/// </summary>
	public class AccountPurger
	{
		private readonly IAuth _auth;
		private readonly ILinkedRecordAnonymizer _anonymizer;
		private readonly ILogger<AccountPurger> _logger;

		public AccountPurger(IAuth auth, ILinkedRecordAnonymizer anonymizer, ILogger<AccountPurger> logger)
		{
			_auth = auth;
			_anonymizer = anonymizer;
			_logger = logger;
		}

		/// <returns>How many logins were purged.</returns>
		public async Task<int> PurgeExpiredAsync(DateTime utcNow, TimeSpan gracePeriod, CancellationToken cancellationToken)
		{
			if (gracePeriod <= TimeSpan.Zero)
			{
				throw new ArgumentOutOfRangeException(nameof(gracePeriod), "The grace period must be positive.");
			}

			var due = await _auth.GetUsersDisabledBefore(utcNow - gracePeriod, cancellationToken);
			var purged = 0;

			foreach (var user in due)
			{
				cancellationToken.ThrowIfCancellationRequested();
				try
				{
					await PurgeOneAsync(user, cancellationToken);
					purged++;
				}
				catch (Exception ex) when (ex is not OperationCanceledException)
				{
					// One bad record shouldn't stop the rest; the next run retries it.
					_logger.LogError(ex, "Account purge failed for user {UserId}; will retry on the next run", user.Id);
				}
			}

			return purged;
		}

		private async Task PurgeOneAsync(User user, CancellationToken cancellationToken)
		{
			if (user.PatientId is Guid patientId)
			{
				await _anonymizer.AnonymizePatientAsync(patientId, cancellationToken);
			}

			if (user.DoctorId is Guid doctorId)
			{
				await _anonymizer.AnonymizeDoctorAsync(doctorId, cancellationToken);
			}

			// Login last: if anonymizing fails, the disabled login stays and the next run tries again.
			await _auth.RemoveUser(user.Id, cancellationToken);

			_logger.LogWarning(
				"Account purged: user {UserId} ({Role}), disabled at {DisabledAt:o}; patient record {PatientId} and doctor record {DoctorId} anonymized",
				user.Id, user.GetEffectiveRole(), user.DisabledAt, user.PatientId, user.DoctorId);
		}
	}
}
