using AutoMapper;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Interfaces;
using DoctorClient;

namespace PatientMicroservice.Commands
{
	public class AddPrescriptionCommandHandler : IRequestHandler<AddPrescriptionCommand, Prescription>
	{
		private readonly IMapper _mapper;
		private readonly IPatientRepository _PatientRepository;
		private readonly IMediator _mediator;
		private readonly IDoctorServiceClient _doctorClient;


		public AddPrescriptionCommandHandler(IMapper mapper, IPatientRepository PatientRepository, IMediator mediator,IDoctorServiceClient doctorClient)
		{
			_mapper = mapper;
			_PatientRepository = PatientRepository;
			_mediator = mediator;
			_doctorClient = doctorClient;
		}

		public async Task<Prescription?> Handle(AddPrescriptionCommand request, CancellationToken cancellationToken)
		{
			var patient = await _PatientRepository.GetByPatientIdAsync(Guid.Parse(request.PatientID));
			var doctor = await _doctorClient.GetDoctorByIdAsync(Guid.Parse(request.DoctorId), cancellationToken);
			if (patient!=null && doctor!=null)
			{
				if (patient.prescription is null)
				{
					var prescription = new Prescription(request.DoctorId,request.MedicineDetails, request.DateIssued);
					patient.AddPrescription(prescription);
					await _PatientRepository.UpdateEntitiesAsync(patient);
					return patient.prescription;
				}
				else
				{
					patient.prescription.Update(request.DoctorId,request.MedicineDetails, request.DateIssued);
					await _PatientRepository.UpdateEntitiesAsync(patient);
					return patient.prescription;
				}
			}
			return null;
		}
	}
}
