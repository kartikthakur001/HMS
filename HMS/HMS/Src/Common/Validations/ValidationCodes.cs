using System.Reflection;
using FluentValidation;
using FluentValidation.Results;

namespace Common.Validations
{
    public static class ValidationCodes
    {
        [Message("Patient with Requested Id is not found.")]
        public static readonly string Patient = "Patient";

        [Message("Doctor with Requested Id is not found.")]
        public static readonly string Doctor = "Doctor";

        [Message("The new schedule overlaps with an existing schedule.")]
        public static readonly string OverlappingSchedule = "OverlappingSchedule";

        [Message("Appointment's Record does not exist")]
        public static readonly string Appointment = "Appointment"; 

        [Message("Schedule with requested Id is not found.")]
        public static readonly string Schedule = "Schedule"; 

        [Message("Doctor is not available at this time")]

        public static readonly string DoctorNotAvailable = "DoctorNotAvailable";

        public static string? GetErrorMessage(string validationCode)
        {
            var field = typeof(ValidationCodes).GetField(validationCode);
            return field?.GetCustomAttribute<MessageAttribute>()?.Message;
        }

        public static ValidationException ValidationException(string propertyName, string validationCode)
        {
            return new ValidationException(new List<ValidationFailure>
            {
                new ValidationFailure(propertyName, GetErrorMessage(validationCode))
                {
                    ErrorCode = validationCode
                }
            });
        }
    }

    public class ValidationLanguageManager : FluentValidation.Resources.LanguageManager
    {
        public ValidationLanguageManager()
        {
            foreach (var language in new string[] { "en", "en-US" })
            {
                foreach (var field in typeof(ValidationCodes).GetFields())
                {
                    var message = field.GetCustomAttribute<MessageAttribute>()?.Message;
                    if (message is not null)
                    {
                        AddTranslation(language, field.Name, message);
                    }
                }
            }
        }
    }

    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
    public sealed class MessageAttribute : Attribute
    {
        public string Message { get; }

        public MessageAttribute(string message)
        {
            Message = message;
        }
    }
}