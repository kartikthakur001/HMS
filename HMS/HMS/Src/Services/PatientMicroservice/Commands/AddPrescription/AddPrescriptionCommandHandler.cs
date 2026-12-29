using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;
using DoctorClient;
using AutoMapper;
using Common.Validations;

namespace PatientMicroservice.Commands
{
	public class AddPrescriptionCommandHandler : IRequestHandler<AddPrescriptionCommand, PrescriptionDto>
	{
		private readonly IPatientRepository _PatientRepository;
		private readonly IDoctorServiceClient _doctorClient;
		private readonly IMapper _mapper;

		public AddPrescriptionCommandHandler(IPatientRepository PatientRepository, IDoctorServiceClient doctorClient, IMapper mapper)
		{
			_PatientRepository = PatientRepository;
			_doctorClient = doctorClient;
			_mapper = mapper;
		}

		public async Task<PrescriptionDto> Handle(AddPrescriptionCommand request, CancellationToken cancellationToken)
		{

			var doctor = await _doctorClient.GetDoctorByIdAsync(request.DoctorId, cancellationToken) ?? throw ValidationCodes.ValidationException("Doctor", ValidationCodes.Doctor);
            var patient = await _PatientRepository.GetByPatientIdAsync(request.PatientID, cancellationToken);
			if (patient != null)
			{
				if (patient.Prescription == null)
				{
					var prescription = new Prescription(doctor.DoctorID, request.MedicineDetails, request.DateIssued);
					patient.AddPrescription(prescription);
					await _PatientRepository.UpdateEntitiesAsync(patient, cancellationToken);
					return _mapper.Map<PrescriptionDto>(patient.Prescription) ?? throw new ArgumentNullException(nameof(request), "Prescription not added");
				}
				else
				{
					patient.Prescription.Update(doctor.DoctorID, request.MedicineDetails, request.DateIssued);
					await _PatientRepository.UpdateEntitiesAsync(patient, cancellationToken);
					return _mapper.Map<PrescriptionDto>(patient.Prescription);
				}
			}

			else
			{
				throw ValidationCodes.ValidationException("Patient", ValidationCodes.Patient);
			}
		}
	}
}

