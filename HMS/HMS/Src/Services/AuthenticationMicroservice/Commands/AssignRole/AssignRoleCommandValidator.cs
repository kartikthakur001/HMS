using Common.Authorization;
using FluentValidation;

namespace AuthenticationMicroservice.Commands
{
	public class AssignRoleCommandValidator : AbstractValidator<AssignRoleCommand>
	{
		public AssignRoleCommandValidator()
		{
			RuleFor(v => v.Role)
				.Must(r => r == AppRoles.Patient || r == AppRoles.Doctor)
				.WithMessage($"Role must be {AppRoles.Patient} or {AppRoles.Doctor}");

			RuleFor(v => v.PatientId)
				.Null().When(v => v.Role != AppRoles.Patient)
				.WithMessage("Only a Patient can be linked to a patient record");

			RuleFor(v => v.DoctorId)
				.Null().When(v => v.Role != AppRoles.Doctor)
				.WithMessage("Only a Doctor can be linked to a doctor record");
		}
	}
}
