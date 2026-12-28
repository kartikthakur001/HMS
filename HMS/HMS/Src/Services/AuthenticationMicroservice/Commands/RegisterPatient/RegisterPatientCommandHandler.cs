using AuthenticationMicroservice.Repository;
using MediatR;

namespace AuthenticationMicroservice.Commands
{
	/// <summary>
	/// Creates the patient record first, then the login linked to it. If the login can't be created (for example the
	/// same email signed up a moment earlier), the record is removed again, so a failed sign-up leaves nothing behind.
	/// </summary>
	public class RegisterPatientCommandHandler : IRequestHandler<RegisterPatientCommand, string>
	{
		private readonly IAuth _auth;
		private readonly IPatientRecordWriter _records;
		private readonly ILogger<RegisterPatientCommandHandler> _logger;

		public RegisterPatientCommandHandler(IAuth auth, IPatientRecordWriter records, ILogger<RegisterPatientCommandHandler> logger)
		{
			_auth = auth;
			_records = records;
			_logger = logger;
		}

		public async Task<string> Handle(RegisterPatientCommand request, CancellationToken cancellationToken)
		{
			var email = AuthService.NormalizeEmail(request.Email);
			var name = request.Name.Trim();

			// Checked before creating the record so the common case (email taken) writes nothing.
			if (await _auth.IsEmailRegistered(email, cancellationToken))
			{
				throw new EmailAlreadyRegisteredException();
			}

			if (!RegisterPatientCommandValidator.TryParseGender(request.Gender, out var gender))
			{
				// The validator has already refused this; kept so the handler is safe on its own.
				throw new ArgumentException("Unknown gender.", nameof(request));
			}

			var patientId = await _records.CreateAsync(
				new NewPatientRecord(name, email, request.DateOfBirth, gender, request.ContactNumber.Trim()),
				cancellationToken);

			try
			{
				// Not the request's token: a cancel during the save could leave a login whose record is then removed below.
				var token = await _auth.RegisterLinkedPatient(name, email, request.Password, patientId, CancellationToken.None);
				_logger.LogInformation("Patient self sign-up created a login linked to patient record {PatientId}", patientId);
				return token;
			}
			catch (EmailAlreadyRegisteredException)
			{
				// Passed on as it is: the API answers it with 409.
				await RemoveRecord(patientId);
				throw;
			}
			catch (Exception ex)
			{
				await RemoveRecord(patientId);
				throw new InvalidOperationException($"Creating the login for patient record {patientId} failed.", ex);
			}
		}

		private async Task RemoveRecord(Guid patientId)
		{
			try
			{
				// Not tied to the request's token: the clean-up should finish even if the caller has gone.
				await _records.DeleteAsync(patientId, CancellationToken.None);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Could not remove patient record {PatientId} after a failed sign-up; it has no login and can be deleted", patientId);
			}
		}
	}
}
