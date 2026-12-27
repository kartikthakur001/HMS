using Common.Enums;
using FluentValidation;

namespace AuthenticationMicroservice.Commands
{
	public class RegisterPatientCommandValidator : AbstractValidator<RegisterPatientCommand>
	{
		/// <summary>Same as the patient record's rule, so a record made at sign-up can still be edited later.</summary>
		public const int MaxNameLength = 20;

		/// <summary>Oldest date of birth accepted, in years before today.</summary>
		public const int MaxAgeYears = 130;

		// Same pattern as UpsertPatientCommandValidator: 10 digits, optionally grouped 3-3-4.
		public const string PhonePattern = @"^\(?\d{3}\)?[-\s]?\d{3}[-\s]?\d{4}$";

		public RegisterPatientCommandValidator()
			: this(TimeProvider.System)
		{
		}

		public RegisterPatientCommandValidator(TimeProvider clock)
		{
			RuleFor(v => v.Name)
				.Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Enter your name.")
				.Must(name => (name ?? string.Empty).Trim().Length <= MaxNameLength).WithMessage($"Name must be {MaxNameLength} characters or fewer.");

			// Same limits as sign-in (ValidateUserValidator), so any email that can sign up can also sign in.
			RuleFor(v => v.Email)
				.Cascade(CascadeMode.Stop)
				.NotEmpty().WithMessage("Enter your email.")
				.MaximumLength(100).WithMessage("Email must be 100 characters or fewer.")
				.EmailAddress().WithMessage("Enter a valid email address.");

			// The existing password rules (RegistorUserCommandValidator).
			RuleFor(v => v.Password)
				.NotEmpty().WithMessage("Enter a password.")
				.MinimumLength(7).WithMessage("Password must be at least 7 characters.")
				.MaximumLength(128).WithMessage("Password must be 128 characters or fewer.");

			RuleFor(v => v.DateOfBirth)
				.Must(dob => dob != default).WithMessage("Enter your date of birth.")
				.Must(dob => dob <= Today(clock)).WithMessage("Date of birth can't be in the future.")
				.Must(dob => dob >= Today(clock).AddYears(-MaxAgeYears)).WithMessage("Enter a real date of birth.");

			RuleFor(v => v.Gender)
				.Must(gender => TryParseGender(gender, out _)).WithMessage("Choose male or female.");

			RuleFor(v => v.ContactNumber)
				.NotEmpty().WithMessage("Enter your phone number.")
				.Matches(PhonePattern).WithMessage("Enter a 10-digit phone number.");
		}

		/// <summary>Accepts only the enum's names, case-insensitively. Enum.TryParse alone would also accept "1" or "7".</summary>
		public static bool TryParseGender(string? value, out Gender gender)
		{
			gender = default;
			if (string.IsNullOrWhiteSpace(value))
			{
				return false;
			}

			var name = Array.Find(Enum.GetNames<Gender>(), n => string.Equals(n, value.Trim(), StringComparison.OrdinalIgnoreCase));
			return name is not null && Enum.TryParse(name, out gender);
		}

		private static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
	}
}
