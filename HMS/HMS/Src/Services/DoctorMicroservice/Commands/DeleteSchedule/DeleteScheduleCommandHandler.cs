using DoctorMicroservice.Repository;
using MediatR;

namespace DoctorMicroservice.Commands.DeleteSchedule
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
            var doctor = await DoctorRepository.GetByDoctorIdAsync(request.DoctorId);

            var schedule = doctor.Schedules.Find(s => s.ScheduleID == request.ScheduleId);

            if (schedule is null)
            {
                throw new ArgumentNullException(nameof(request), $"Schedule:{request.ScheduleId} could not be found");
            }

            doctor.Schedules.Remove(schedule);
            await DoctorRepository.UpdateEntitiesAsync(doctor);  
        }
        
    }
}