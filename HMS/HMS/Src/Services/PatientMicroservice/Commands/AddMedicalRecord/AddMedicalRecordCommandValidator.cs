using FluentValidation;

namespace PatientMicroservice.Commands
{
    public class AddMedicalRecordCommandValidator :  AbstractValidator<AddMedicalRecordCommand>
    {
        public AddMedicalRecordCommandValidator()
        {
            RuleFor(MR => MR) 
            .NotNull() 
            .WithMessage("Medical Record cannot be null."); 
        }

    }
}