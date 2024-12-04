using AutoMapper;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Interfaces;
using PatientMicroservice.Commands;

namespace PatientMicroservice.Commands
{
	public class AddPrescriptionCommandHandler : IRequestHandler<AddPrescriptionCommand, Prescription>
	{
		private readonly IMapper _mapper;
		private readonly IPatientRepository _PatientRepository;
		private readonly IMediator _mediator;

		public AddPrescriptionCommandHandler(IMapper mapper, IPatientRepository PatientRepository, IMediator mediator)
		{
			_mapper = mapper;
			_PatientRepository = PatientRepository;
			_mediator = mediator;
		}

		public async Task<Prescription?> Handle(AddPrescriptionCommand request, CancellationToken cancellationToken)
		{
			var patient = await _PatientRepository.GetByPatientIdAsync(Guid.Parse(request.PatientID));

			if (patient is not null)
			{
				if (patient.prescription is null)
				{
					var prescription = new Prescription(request.DoctorId,request.MedicineDetails, request.DateIssued, request.DosageInstructions);
					patient.AddPrescription(prescription);
					await _PatientRepository.UpdateEntitiesAsync(patient);
					return patient.prescription;
				}
				else
				{
					patient.prescription.Update(request.DoctorId,request.MedicineDetails, request.DateIssued, request.DosageInstructions);
					await _PatientRepository.UpdateEntitiesAsync(patient);
					return patient.prescription;
				}
			}
			return null;
		}
	}
}
