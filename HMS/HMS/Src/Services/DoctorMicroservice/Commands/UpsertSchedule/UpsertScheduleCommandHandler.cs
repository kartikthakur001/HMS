using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;

namespace DoctorMicroservice.Commands
{
	// Handler for the UpsertScheduleCommand
	public class UpsertScheduleCommandHandler : IRequestHandler<UpsertScheduleCommand, ScheduleDto?>
	{
		private readonly IMapper _mapper;
		private readonly IDoctorRepository _DoctorRepository;

		// Constructor to initialize the handler with the doctor repository
		public UpsertScheduleCommandHandler(IMapper mapper, IDoctorRepository DoctorRepository)
		{
			_mapper = mapper;
			_DoctorRepository = DoctorRepository;
		}

		// Method to handle the AddScheduleCommand
		public async Task<ScheduleDto?> Handle(UpsertScheduleCommand request, CancellationToken cancellationToken)
		{
			// Retrieve the doctor by ID
			var doctor = await _DoctorRepository.GetByDoctorIdAsync(request.DoctorId);
			if (doctor == null)
			{
				return null;
			}
			var newStartTime = request.StartTime;
			var newEndTime = request.EndTime;
			var newDayOfWeek = request.DayOfWeek;

			Schedule schedule;
			if (doctor.Schedules == null)
			{
				schedule = new Schedule(request.DayOfWeek, request.StartTime, request.EndTime, request.IsAvailable);
				// Add the new schedule to the doctor's schedules
				doctor.Schedules ??= new List<Schedule>();
				doctor.Schedules.Add(schedule);
			}
			else
			{
				schedule = doctor.Schedules.Find(s => s.ScheduleID == request.ScheduleID);

				if (schedule == null)
				{
					// Check for overlapping schedules
					CheckForOverlappingSchedules(doctor, newDayOfWeek, newStartTime, newEndTime);
					schedule = new Schedule(newDayOfWeek, newStartTime, newEndTime, request.IsAvailable);
					doctor.Schedules.Add(schedule);
				}
				else
				{
					// Check for overlapping schedules
					CheckForOverlappingSchedules(doctor, newDayOfWeek, newStartTime, newEndTime);
					schedule.Update(newDayOfWeek, newStartTime, newEndTime, request.IsAvailable);
				}

			}
			// Save changes to the repository
			await _DoctorRepository.UpdateEntitiesAsync(doctor);

			// Return the added schedule
			return _mapper.Map<ScheduleDto>(schedule);
		}

		// Method to check for overlapping schedules
		private static void CheckForOverlappingSchedules(Doctor doctor, DayOfWeek newDayOfWeek, TimeOnly newStartTime, TimeOnly newEndTime)
		{
			foreach (var existingSchedule in doctor.Schedules)
			{
				if (existingSchedule.DayOfWeek == newDayOfWeek &&
					((newStartTime >= existingSchedule.StartTime && newStartTime < existingSchedule.EndTime) ||
					(newEndTime > existingSchedule.StartTime && newEndTime <= existingSchedule.EndTime) ||
					(newStartTime <= existingSchedule.StartTime && newEndTime >= existingSchedule.EndTime)))
				{
					throw new InvalidOperationException("The new schedule overlaps with an existing schedule.");
				}
			}
		}
	}
}
