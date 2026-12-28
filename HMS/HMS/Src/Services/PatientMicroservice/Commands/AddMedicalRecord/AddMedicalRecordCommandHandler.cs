using AutoMapper;
using MediatR;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;


namespace PatientMicroservice.Commands
{
	public class AddMedicalRecordCommandHandler : IRequestHandler<AddMedicalRecordCommand, MedicalRecord>
	{
		private readonly IPatientRepository _PatientRepository;
		public AddMedicalRecordCommandHandler(IMapper mapper, IPatientRepository ScheduleRepository)
		{
			_PatientRepository = ScheduleRepository;
		}

		public async Task<MedicalRecord> Handle(AddMedicalRecordCommand request, CancellationToken cancellationToken)
		{
			var patient = await _PatientRepository.GetByPatientIdAsync(Guid.Parse(request.PatientID), cancellationToken);

			if (patient is not null)
			{
				if (patient.MedicalRecord is null)
				{
					var medicalRecord = new MedicalRecord(request.Diagnosis, request.Treatment, request.DateOfVisit, request.TestResults);
					patient.AddMedicalRecord(medicalRecord);
					await _PatientRepository.UpdateEntitiesAsync(patient, cancellationToken);
					return patient.MedicalRecord ?? throw new ArgumentNullException(nameof(request), "MedicalRecord not added");
				}

				else
				{
					patient.MedicalRecord.Update(request.Diagnosis, request.Treatment, request.DateOfVisit, request.TestResults);
					await _PatientRepository.UpdateEntitiesAsync(patient, cancellationToken);
					return patient.MedicalRecord;
				}
			}

			throw new ArgumentException("Medical Record not added", nameof(request));
		}
	}
}
