using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;

namespace DoctorMicroservice.Commands
{
	public class UpsertDoctorCommandHandler : IRequestHandler<UpsertDoctorCommand, Guid>
	{
		private readonly IDoctorRepository _doctorRepository;

		public UpsertDoctorCommandHandler(IDoctorRepository doctorRepository)
		{
			_doctorRepository = doctorRepository;
		}

		public async Task<Guid> Handle(UpsertDoctorCommand request, CancellationToken cancellationToken)
		{
			var existingDoctor = await _doctorRepository.GetByDoctorIdAsync(request.DoctorID, cancellationToken);

			if (existingDoctor is not null)
			{
				existingDoctor.Update(request.Name, request.SpecializationType, request.LicenseNumber, request.ContactInfo, request.HospitalAffiliation);

				await _doctorRepository.UpdateEntitiesAsync(existingDoctor, cancellationToken);

				return existingDoctor.DoctorID;
			}

			else if (request.DoctorID == Guid.Empty)
			{
				var doctor = new Doctor(request.Name, request.SpecializationType, request.LicenseNumber, request.ContactInfo, request.HospitalAffiliation);

				doctor.SetHospitalLocation(request.HospitalLatitude, request.HospitalLongitude, request.HospitalCity, request.HospitalPinCode);

				await _doctorRepository.AddEntitiesAsync(doctor, cancellationToken);

				return doctor.DoctorID;
			}
			else
			{
				throw new KeyNotFoundException("Doctor Record does not exist");
			}
		}
	}
}
