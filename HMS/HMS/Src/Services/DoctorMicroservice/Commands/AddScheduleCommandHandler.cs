using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Interfaces;
using DoctorMicroservice.Commands;

namespace ScheduleMicroservice.Commands
{
	public class AddScheduleCommandHandler : IRequestHandler<AddScheduleCommand, ScheduleDto>
	{
		private readonly IMapper _mapper;
		private readonly IDoctorRepository _DoctorRepository;
		private readonly IMediator _mediator;

		public AddScheduleCommandHandler(IMapper mapper, IDoctorRepository ScheduleRepository, IMediator mediator)
		{
			_mapper = mapper;
			_DoctorRepository = ScheduleRepository;
			_mediator = mediator;
		}

		public async Task<ScheduleDto> Handle(AddScheduleCommand request, CancellationToken cancellationToken)
		{
			var existingSchedule = await _DoctorRepository.GetByDoctorIdAsync(Guid.Parse(request.DoctorID));

			if (existingSchedule.Schedule is null)
			{
				var schedule = new Schedule(request.DayOfWeek, request.StartTime, request.EndTime, request.IsAvailable);
				existingSchedule.AddSchedule(schedule);
				await _DoctorRepository.UpdateEntitiesAsync(existingSchedule);
				return _mapper.Map<ScheduleDto>(schedule);
			}

			else
			{
				existingSchedule.Schedule.Update(request.DayOfWeek, request.StartTime, request.EndTime, request.IsAvailable);
                await _DoctorRepository.UpdateEntitiesAsync(existingSchedule);
				var schedule  = existingSchedule.Schedule;
				return _mapper.Map<ScheduleDto>(schedule);
			}
		}
	}
}
