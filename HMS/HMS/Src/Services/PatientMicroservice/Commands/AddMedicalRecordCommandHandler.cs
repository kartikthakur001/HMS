using AutoMapper;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Interfaces;
using PatientMicroservice.Commands;

namespace PatientMicroservice.Commands
{
	public class AddMedicalRecordCommandHandler : IRequestHandler<AddMedicalRecordCommand, MedicalRecord>
	{
		private readonly IMapper _mapper;
		private readonly IPatientRepository _PatientRepository;

		public AddMedicalRecordCommandHandler(IMapper mapper, IPatientRepository ScheduleRepository)
		{
			_mapper = mapper;
			_PatientRepository = ScheduleRepository;
		}

		public async Task<MedicalRecord?> Handle(AddMedicalRecordCommand request, CancellationToken cancellationToken)
		{
			var patient = await _PatientRepository.GetByPatientIdAsync(Guid.Parse(request.PatientID));

			if (patient is not null)
			{
				if (patient.medicalRecord is null)
				{
					var medicalRecord = new MedicalRecord(request.Diagnosis, request.Treatment, request.DateOfVisit, request.TestResults);
					patient.AddMedicalRecord(medicalRecord);
					await _PatientRepository.UpdateEntitiesAsync(patient);
					return patient.medicalRecord;
				}

				else
				{
					patient.medicalRecord.Update(request.Diagnosis, request.Treatment, request.DateOfVisit, request.TestResults);
					await _PatientRepository.UpdateEntitiesAsync(patient);
					return patient.medicalRecord;
				}
			}
			return null;
		}
	}
}
