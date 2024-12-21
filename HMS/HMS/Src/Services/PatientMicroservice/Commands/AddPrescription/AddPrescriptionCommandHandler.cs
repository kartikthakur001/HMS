using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;
using DoctorClient;
using AutoMapper;

namespace PatientMicroservice.Commands
{
	public class AddPrescriptionCommandHandler : IRequestHandler<AddPrescriptionCommand, PrescriptionDto>
	{
		private readonly IPatientRepository _PatientRepository;
		private readonly IDoctorServiceClient _doctorClient;
		private readonly IMapper _mapper;

		public AddPrescriptionCommandHandler(IPatientRepository PatientRepository, IDoctorServiceClient doctorClient,IMapper mapper)
		{
			_PatientRepository = PatientRepository;
			_doctorClient = doctorClient;
			_mapper =  mapper;
		}

		public async Task<PrescriptionDto> Handle(AddPrescriptionCommand request, CancellationToken cancellationToken)
		{
			try
			{
				var patient = await _PatientRepository.GetByPatientIdAsync(Guid.Parse(request.PatientID));
				var doctor = await _doctorClient.GetDoctorByIdAsync(Guid.Parse(request.DoctorId), cancellationToken);

				if (patient != null && doctor != null)
				{
					if (patient.prescription is null)
					{
						var prescription = new Prescription(request.DoctorId, request.MedicineDetails, request.DateIssued);
						patient.AddPrescription(prescription);
						await _PatientRepository.UpdateEntitiesAsync(patient);
						return _mapper.Map<PrescriptionDto>(patient.prescription) ?? throw new ArgumentNullException(nameof(request), "Prescriptions not added");
					}
					else
					{
						patient.prescription.Update(request.MedicineDetails, request.DateIssued);
						await _PatientRepository.UpdateEntitiesAsync(patient);
						return _mapper.Map<PrescriptionDto>(patient.prescription);
					}
				}

				else
				{
					throw new ArgumentNullException(nameof(request), "Prescriptions not added");
				}
			}
			catch (Exception ex)
			{
				throw new ArgumentException(ex.Message);
			}
		}
	}
}
