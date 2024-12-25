using System.Runtime.CompilerServices;
using Common.Enums;
using FluentValidation;

namespace PatientMicroservice.Commands
{
    public class AddPrescriptionCommandValidator : AbstractValidator<AddPrescriptionCommand>
    {
        public AddPrescriptionCommandValidator()
        {
            RuleFor(x => x.DoctorId).NotEmpty().WithMessage("Enter DoctorId");
            RuleFor(x => x.PatientID).NotEmpty().WithMessage("Enter PatientID");
            RuleFor(x => x.DateIssued).NotEmpty();
            RuleFor(x => x.MedicineDetails).NotEmpty().WithMessage("Enter Medicine");
            RuleForEach(x => x.MedicineDetails).ChildRules(medicine =>
            {
                medicine.RuleFor(m => m.DosageInstructions.ToString()).NotEmpty().IsEnumName(typeof(DosageInstruction), false);
            });
        }

    }
}
