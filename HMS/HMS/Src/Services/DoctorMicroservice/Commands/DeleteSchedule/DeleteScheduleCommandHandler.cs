using Common.Validations;
using DoctorMicroservice.Repository;
using FluentValidation;
using MediatR;

namespace DoctorMicroservice.Commands
{
    public class DeleteScheduleCommandHandler: IRequestHandler<DeleteScheduleCommand>
    {
        private readonly IDoctorRepository DoctorRepository;

		public DeleteScheduleCommandHandler(IDoctorRepository repository)
		{
			DoctorRepository = repository;
		}

		public async Task Handle(DeleteScheduleCommand request, CancellationToken cancellationToken)
		{
            var doctor = await DoctorRepository.GetByDoctorIdAsync(request.DoctorId, cancellationToken) ?? throw ValidationCodes.ValidationException("Doctor", ValidationCodes.Doctor);

            var schedule = doctor.Schedules.Find(s => s.ScheduleID == request.ScheduleId) ?? throw ValidationCodes.ValidationException("Schedule", ValidationCodes.Schedule);
            doctor.Schedules.Remove(schedule);
            await DoctorRepository.UpdateEntitiesAsync(doctor, cancellationToken);  
        }
        
    }
}