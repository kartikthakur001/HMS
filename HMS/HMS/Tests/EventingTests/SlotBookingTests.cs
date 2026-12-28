using AppointmentMicroservice.Commands;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Repository;
using AutoMapper;
using Common.Caching;
using Common.Enums;
using Common.Scheduling;
using DoctorClient;
using ClientSchedule = DoctorClient.DTOs.ScheduleDto;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using Microsoft.EntityFrameworkCore;
using Moq;
using PatientClient;
using DoctorDb = DoctorMicroservice.Entities.CosmosDbContext;

namespace EventingTests
{
	public class SlotBookingTests
	{
		private static readonly DateOnly Day = new(2027, 1, 5);

		private readonly Func<DoctorDb> _doctors;
		private readonly Doctor _doctor;
		private readonly Schedule _slot = new(Day, new TimeOnly(10, 0), new TimeOnly(12, 0), true) { ScheduleID = Guid.NewGuid() };

		public SlotBookingTests()
		{
			var options = new DbContextOptionsBuilder<DoctorDb>().UseInMemoryDatabase("doctors-" + Guid.NewGuid()).Options;
			_doctors = () => new DoctorDb(options);
			_doctor = new Doctor("Mehta", Specialization.Cardiology, "L-1", "9999999999", "City Care") { DoctorID = Guid.NewGuid() };
			_doctor.Schedules.Add(_slot);

			using var context = _doctors();
			context.Entry(_doctor).Property("CreatedAt").CurrentValue = TestData.Now;
			context.Doctors.Add(_doctor);
			context.SaveChanges();
		}

		private static readonly DateTime TenOClock = Day.ToDateTime(new TimeOnly(10, 0));

		private static Task<SlotHolderState> State(SlotHolderState state) => Task.FromResult(state);

		private static SlotRequest Visit(DateTime? startsAt = null, Guid? patientId = null, int minutes = 20) =>
			new(Guid.NewGuid(), patientId ?? Guid.NewGuid(), startsAt ?? TenOClock, minutes);

		private async Task<SlotHoldResult> HoldAsync(SlotRequest request, SlotHolderState currentHolder = SlotHolderState.Holding, DateTime? now = null)
		{
			await using var context = _doctors();
			var reservations = new SlotReservations(context, Mock.Of<ICacheService>(), new FixedTimeProvider(now ?? TestData.Now));
			return await reservations.TryHoldAsync(_doctor.DoctorID, request, (_, _, _) => State(currentHolder));
		}

		[Fact]
		public async Task AFreeTimeIsHeld_AndALiveHolderKeepsIt()
		{
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit()));
			Assert.Equal(SlotHoldResult.SlotTaken, await HoldAsync(Visit()));
		}

		[Fact]
		public async Task ACancelledHoldersTimeCanBeTaken()
		{
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit()));
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit(), SlotHolderState.Released));
		}

		[Fact]
		public async Task AnUnsavedHolderIsHonouredForOneMinuteOnly()
		{
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit()));
			Assert.Equal(SlotHoldResult.SlotTaken, await HoldAsync(Visit(), SlotHolderState.Missing, TestData.Now.AddSeconds(30)));
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit(), SlotHolderState.Missing, TestData.Now.AddMinutes(2)));
		}

		[Fact]
		public async Task AnotherTimeTheSameDayIsFree_ButNotForTheSamePatient()
		{
			var patient = Guid.NewGuid();
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit(patientId: patient)));

			Assert.Equal(SlotHoldResult.PatientAlreadyBooked, await HoldAsync(Visit(TenOClock.AddMinutes(50), patient)));
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit(TenOClock.AddMinutes(25))));
		}

		[Fact]
		public async Task ALongVisitCoversTheNextStart()
		{
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit(minutes: 40)));

			Assert.Equal(SlotHoldResult.SlotTaken, await HoldAsync(Visit(TenOClock.AddMinutes(25))));
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit(TenOClock.AddMinutes(50))));
		}

		[Fact]
		public async Task BlockedTimeIsRefused()
		{
			await using (var context = _doctors())
			{
				var doctor = await context.Doctors.SingleAsync();
				doctor.BlockedTimes.Add(new BlockedTime { Date = Day });
				await context.SaveChangesAsync();
			}

			Assert.Equal(SlotHoldResult.SlotTaken, await HoldAsync(Visit()));
		}

		[Fact]
		public async Task WhenAnotherBookingSavesFirst_TheSecondIsRefused()
		{
			Assert.Equal(SlotHoldResult.Held, await HoldAsync(Visit()));
			var winner = Visit();

			await using var context = _doctors();
			var reservations = new SlotReservations(context, Mock.Of<ICacheService>(), new FixedTimeProvider(TestData.Now));
			var result = await reservations.TryHoldAsync(_doctor.DoctorID, Visit(), async (holder, _, token) =>
			{
				if (holder == winner.AppointmentId)
				{
					return SlotHolderState.Holding;
				}

				// While this request is deciding, another one takes the time and changes the document's ETag.
				await using var other = _doctors();
				var doctor = await other.Doctors.SingleAsync(token);
				doctor.Holds.Clear();
				doctor.Hold(winner, TestData.Now, DateOnly.FromDateTime(TestData.Now));
				other.Entry(doctor).Property("_etag").CurrentValue = "changed";
				await other.SaveChangesAsync(token);
				return SlotHolderState.Released;
			});

			Assert.Equal(SlotHoldResult.SlotTaken, result);
			await using var check = _doctors();
			// Only presence is checked: holds are part of the doctor's document in Cosmos, but separate rows in the
			// in-memory store, which keeps the loser's row even though its save failed.
			Assert.Contains((await check.Doctors.SingleAsync()).Holds, h => h.AppointmentID == winner.AppointmentId);
		}

		[Fact]
		public async Task Booking_ATimeWithALiveAppointmentIsRefused_AndFreedByCancelling()
		{
			// Saved before visits had a length, so it counts as a short visit.
			var taken = new Appointment(Guid.NewGuid(), "Asha", _doctor.DoctorID, "Mehta", "Checkup", TenOClock, Status.Booked)
			{
				AppointmentID = Guid.NewGuid(),
			};
			var repository = RepositoryHolding(taken);

			await Assert.ThrowsAsync<SlotTakenException>(() => BookAsync(repository, Request()));

			taken.Cancel(Common.IntegrationEvents.CancelledBy.Patient, null, TestData.Now);
			Assert.NotEqual(Guid.Empty, await BookAsync(repository, Request()));
		}

		[Fact]
		public async Task Booking_ASecondVisitOnTheSameDayIsRefused()
		{
			var patient = Guid.NewGuid();
			var first = new Appointment(patient, "Ravi", _doctor.DoctorID, "Mehta", "Checkup", TenOClock, Status.Booked)
			{
				AppointmentID = Guid.NewGuid(),
			};

			var refused = await Assert.ThrowsAsync<BookingRefusedException>(
				() => BookAsync(RepositoryHolding(first), Request(TenOClock.AddMinutes(50), patient)));

			Assert.Contains("per day", refused.Message);
		}

		[Fact]
		public async Task Booking_LessThanAnHourAheadIsRefused()
		{
			// 09:30 in India is 04:00 UTC, half an hour before the 10:00 visit.
			var now = Day.ToDateTime(new TimeOnly(4, 0), DateTimeKind.Utc);

			var refused = await Assert.ThrowsAsync<BookingRefusedException>(() => BookAsync(RepositoryHolding(), Request(), now));

			Assert.Contains("1 hour", refused.Message);
		}

		[Fact]
		public async Task Booking_SavesTheLengthAndTheDoctorsPriceForIt()
		{
			Appointment? saved = null;
			var repository = new Mock<IAppointmentRepository>();
			repository.Setup(r => r.GetByDoctorFromDatabaseAsync(_doctor.DoctorID, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<Appointment>());
			repository.Setup(r => r.AddEntitiesAsync(It.IsAny<Appointment>(), It.IsAny<CancellationToken>()))
				.Callback<Appointment, CancellationToken>((appointment, _) => saved = appointment)
				.ReturnsAsync(true);
			var command = Request();
			command.DurationMinutes = 40;

			await BookAsync(repository.Object, command);

			Assert.Equal(40, saved!.DurationMinutes);
			Assert.Equal(900m, saved.Fee);
		}

		private UpsertAppointmentCommand Request(DateTime? startsAt = null, Guid? patientId = null) => new()
		{
			PatientID = patientId ?? Guid.NewGuid(),
			DoctorID = _doctor.DoctorID,
			ReasonforVisit = "Checkup",
			AppointmentDateTime = startsAt ?? TenOClock,
			Status = nameof(Status.Booked),
		};

		private IAppointmentRepository RepositoryHolding(params Appointment[] appointments)
		{
			var repository = new Mock<IAppointmentRepository>();
			repository.Setup(r => r.GetByDoctorFromDatabaseAsync(_doctor.DoctorID, It.IsAny<CancellationToken>()))
				.ReturnsAsync(appointments.ToList());
			return repository.Object;
		}

		private async Task<Guid> BookAsync(IAppointmentRepository repository, UpsertAppointmentCommand command, DateTime? now = null)
		{
			var doctorClient = new Mock<IDoctorServiceClient>();
			doctorClient.Setup(c => c.GetDoctorByIdAsync(_doctor.DoctorID, It.IsAny<CancellationToken>())).ReturnsAsync(new DoctorClient.DTOs.DoctorDto
			{
				DoctorID = _doctor.DoctorID,
				Name = "Mehta",
				Fee20Minutes = 500,
				Fee40Minutes = 900,
				Schedules = [new ClientSchedule { ScheduleID = _slot.ScheduleID, Date = Day, StartTime = _slot.StartTime, EndTime = _slot.EndTime, IsAvailable = true }],
			});
			var patientClient = new Mock<IPatientServiceClient>();
			patientClient.Setup(c => c.GetPatientDataByIdAsync(command.PatientID, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new PatientClient.DTOs.PatientDto { Name = "Ravi" });

			await using var context = _doctors();
			var handler = new UpsertAppointmentCommandHandler(
				Mock.Of<IMapper>(), repository, patientClient.Object, doctorClient.Object,
				new SlotReservations(context, Mock.Of<ICacheService>(), new FixedTimeProvider(now ?? TestData.Now)),
				new FixedTimeProvider(now ?? TestData.Now));
			return await handler.Handle(command, default);
		}
	}
}
