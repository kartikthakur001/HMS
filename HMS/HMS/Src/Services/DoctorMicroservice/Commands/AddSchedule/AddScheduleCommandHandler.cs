using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using DoctorMicroservice.Commands;

namespace ScheduleMicroservice.Commands
{
	public class AddScheduleCommandHandler : IRequestHandler<AddScheduleCommand, ScheduleDto?>
	{
		private readonly IMapper _mapper;
		private readonly IDoctorRepository _DoctorRepository;
		public AddScheduleCommandHandler(IMapper mapper, IDoctorRepository ScheduleRepository)
		{
			_mapper = mapper;
			_DoctorRepository = ScheduleRepository;
		}

		public async Task<ScheduleDto?> Handle(AddScheduleCommand request, CancellationToken cancellationToken)
		{
			var doctor = await _DoctorRepository.GetByDoctorIdAsync(Guid.Parse(request.DoctorID));
			var schedule = doctor?.Schedules?.FirstOrDefault(x => x.StartTime == request.StartTime || x.EndTime == request.EndTime ||(x.StartTime == request.StartTime && x.EndTime == request.EndTime));
			if (schedule==null)
			{
				var schedule1 = new Schedule(request.DayOfWeek, request.StartTime, request.EndTime, request.IsAvailable);
				doctor.AddSchedule(schedule1);
				await _DoctorRepository.UpdateEntitiesAsync(doctor);
				return _mapper.Map<ScheduleDto>(schedule1);

			}
			else
			{
				schedule.Update(request.DayOfWeek, request.StartTime, request.EndTime, request.IsAvailable);
				await _DoctorRepository.UpdateEntitiesAsync(doctor);
				return _mapper.Map<ScheduleDto>(schedule);
			}
		}
	}
}
