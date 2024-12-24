using FluentValidation;

namespace PatientMicroservice.Commands
{
    public class AddMedicalRecordCommandValidator : AbstractValidator<AddMedicalRecordCommand>
    {
        public AddMedicalRecordCommandValidator()
        {
            RuleFor(MR => MR).NotNull().WithMessage("Medical Record cannot be null.");
            RuleFor(MR => MR.PatientID).NotEmpty().WithMessage("PatientId is required.");
            RuleFor(MR => MR.Diagnosis).NotEmpty().WithMessage("DoctorId is required.");
            RuleFor(MR => MR.Treatment).NotEmpty().WithMessage("Treatment is required.");
            RuleFor(MR => MR.DateOfVisit).NotEmpty().WithMessage("DateOfVisit is required.");
            RuleFor(MR => MR.TestResults).NotEmpty().WithMessage("TestResults is required.");
        }
    }
}