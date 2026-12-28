using AutoMapper;
using MediatR;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using Common.Validations;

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
			var doctor = await _DoctorRepository.GetByDoctorIdAsync(request.DoctorId, cancellationToken) ?? throw ValidationCodes.ValidationException("Doctor", ValidationCodes.Doctor);
            var newStartTime = request.StartTime;
			var newEndTime = request.EndTime;
			var newDate = request.Date;
			Schedule schedule;
			if (doctor.Schedules == null)
			{
				schedule = new Schedule(request.Date, request.StartTime, request.EndTime, request.IsAvailable);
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
					CheckForOverlappingSchedules(doctor, newDate, newStartTime, newEndTime);
					schedule = new Schedule(newDate, newStartTime, newEndTime, request.IsAvailable);
					doctor.Schedules.Add(schedule);
				}

				else if (schedule.Date == newDate && schedule.StartTime == newStartTime && schedule.EndTime == newEndTime)
				{
					// Update the availability of the schedule
					schedule.SetAvailability(request.IsAvailable);
				}

				else
				{
					// Check for overlapping schedules
					CheckForOverlappingSchedules(doctor, newDate, newStartTime, newEndTime, schedule);
					schedule.Update(newDate, newStartTime, newEndTime, request.IsAvailable);
				}

			}
			// Save changes to the repository
			await _DoctorRepository.UpdateEntitiesAsync(doctor, cancellationToken);

			// Return the added schedule
			return _mapper.Map<ScheduleDto>(schedule);
		}

		// Method to check for overlapping schedules. 'current' is the slot being moved, which can't clash with itself.
		private static void CheckForOverlappingSchedules(Doctor doctor, DateOnly newDate, TimeOnly newStartTime, TimeOnly newEndTime, Schedule? current = null)
		{
			foreach (var existingSchedule in doctor.Schedules)
			{
				if (!ReferenceEquals(existingSchedule, current) && existingSchedule.Date == newDate &&
					((newStartTime >= existingSchedule.StartTime && newStartTime < existingSchedule.EndTime) ||
					(newEndTime > existingSchedule.StartTime && newEndTime <= existingSchedule.EndTime) ||
					(newStartTime <= existingSchedule.StartTime && newEndTime >= existingSchedule.EndTime)))
				{
					throw ValidationCodes.ValidationException("OverlappingSchedule", ValidationCodes.OverlappingSchedule);
				}
			}
		}
	}
}
