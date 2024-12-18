using FluentValidation;

namespace PatientMicroservice.Commands
{
    public class DeletePatientCommandValidator : AbstractValidator<DeletePatientCommand>
    {
        public DeletePatientCommandValidator()
        {
            RuleFor(x => x.PatientId).NotEmpty();
        }
        
    }
}