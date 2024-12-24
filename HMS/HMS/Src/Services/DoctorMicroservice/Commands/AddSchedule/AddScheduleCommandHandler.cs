using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;

namespace DoctorMicroservice.Commands
{
	// Handler for the AddScheduleCommand
	public class AddScheduleCommandHandler : IRequestHandler<AddScheduleCommand, ScheduleDto?>
	{
		private readonly IMapper _mapper;
		private readonly IDoctorRepository _DoctorRepository;

		// Constructor to initialize the handler with the doctor repository
		public AddScheduleCommandHandler(IMapper mapper, IDoctorRepository DoctorRepository)
		{
			_mapper = mapper;
			_DoctorRepository = DoctorRepository;
		}

		// Method to handle the AddScheduleCommand
		public async Task<ScheduleDto?> Handle(AddScheduleCommand request, CancellationToken cancellationToken)
		{
			request.SetScheduleId(Guid.NewGuid());
			// Retrieve the doctor by ID
			var doctor = await _DoctorRepository.GetByDoctorIdAsync(Guid.Parse(request.DoctorId));
			if (doctor == null || doctor.Schedules == null)
			{
				return null;
			}

			// Check for overlapping schedules
			var newStartTime = request.StartTime;
			var newEndTime = request.EndTime;
			var newDayOfWeek = request.DayOfWeek;
			foreach (var existingSchedule in doctor.Schedules)
			{
				if (existingSchedule.DayOfWeek == newDayOfWeek &&
                    ((newStartTime >= existingSchedule.StartTime && newStartTime < existingSchedule.EndTime) ||
                    (newEndTime > existingSchedule.StartTime && newEndTime <= existingSchedule.EndTime) ||
                    (newStartTime <= existingSchedule.StartTime && newEndTime >= existingSchedule.EndTime)))
				{
					// If there is an overlap, return null or throw an exception
					throw new InvalidOperationException("The new schedule overlaps with an existing schedule.");
				}
			}

			// Create the new schedule
			var schedule = new Schedule(request.DayOfWeek, request.StartTime, request.EndTime, request.IsAvailable);

			// Add the new schedule to the doctor's schedules
			doctor.Schedules.Add(schedule);

			// Save changes to the repository
			await _DoctorRepository.UpdateEntitiesAsync(doctor);

			// Return the added schedule
			return _mapper.Map<ScheduleDto>(schedule);
		}
	}
}
