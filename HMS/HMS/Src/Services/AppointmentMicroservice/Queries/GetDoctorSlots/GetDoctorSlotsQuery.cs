using AppointmentMicroservice.Repository;
using Common.Scheduling;
using DoctorClient;
using MediatR;

namespace AppointmentMicroservice.Queries
{
	/// <summary>A time and the visit lengths still free from it. No lengths means it's taken.</summary>
	public sealed record SlotDto(DateTime StartsAt, IReadOnlyList<int> FreeMinutes);

	/// <summary><see cref="AlreadyBooked"/> means the asking patient has a visit with this doctor that day.</summary>
	public sealed record SlotDayDto(DateOnly Date, bool AlreadyBooked, IReadOnlyList<SlotDto> Slots);

	/// <summary>Null when there is no such doctor.</summary>
	public sealed record GetDoctorSlotsQuery(Guid DoctorId, Guid PatientId) : IRequest<List<SlotDayDto>?>;

	public sealed class GetDoctorSlotsQueryHandler(
		IAppointmentRepository appointments,
		IDoctorServiceClient doctors,
		TimeProvider timeProvider) : IRequestHandler<GetDoctorSlotsQuery, List<SlotDayDto>?>
	{
		public async Task<List<SlotDayDto>?> Handle(GetDoctorSlotsQuery request, CancellationToken cancellationToken)
		{
			var doctor = await doctors.GetDoctorByIdAsync(request.DoctorId, cancellationToken);
			if (doctor is null) return null;

			var working = doctor.Schedules.Where(s => s.IsAvailable).Select(s => new TimeRange(s.Date, s.StartTime, s.EndTime));
			var blocked = doctor.BlockedTimes.Select(b => b.ToRange()).ToList();
			var earliest = ClinicClock.Now(timeProvider) + SlotPlanner.BookingCutoff;

			var booked = (await appointments.GetByDoctorFromDatabaseAsync(request.DoctorId, cancellationToken))
				.Where(a => a.TakesTime)
				.ToList();

			bool IsFree(DateTime start, int minutes) => !booked.Any(a =>
				SlotPlanner.Clashes(a.AppointmentDateTime, a.DurationMinutes ?? SlotPlanner.DefaultVisitMinutes, start, minutes));

			// A long visit starts on the same times as a short one, but not on those too close to the end or a block.
			var longStarts = SlotPlanner.Starts(working, blocked, SlotPlanner.LongVisitMinutes).ToHashSet();

			List<int> FreeLengths(DateTime start)
			{
				var lengths = new List<int>();
				if (IsFree(start, SlotPlanner.ShortVisitMinutes)) lengths.Add(SlotPlanner.ShortVisitMinutes);
				if (longStarts.Contains(start) && IsFree(start, SlotPlanner.LongVisitMinutes)) lengths.Add(SlotPlanner.LongVisitMinutes);
				return lengths;
			}

			return SlotPlanner.Starts(working, blocked, SlotPlanner.ShortVisitMinutes)
				.Where(start => start >= earliest)
				.GroupBy(DateOnly.FromDateTime)
				.Select(day => new SlotDayDto(
					day.Key,
					booked.Any(a => a.PatientID == request.PatientId && DateOnly.FromDateTime(a.AppointmentDateTime) == day.Key),
					day.Select(start => new SlotDto(start, FreeLengths(start))).ToList()))
				.ToList();
		}
	}
}
