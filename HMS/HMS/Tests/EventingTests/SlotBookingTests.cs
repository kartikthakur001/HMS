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
		private readonly Schedule _slot = new(Day, new TimeOnly(10, 0), new TimeOnly(10, 30), true) { ScheduleID = Guid.NewGuid() };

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

		private static Task<SlotHolderState> State(SlotHolderState state) => Task.FromResult(state);

		private async Task<bool> HoldAsync(Guid appointmentId, SlotHolderState currentHolder, DateTime? now = null)
		{
			await using var context = _doctors();
			var reservations = new SlotReservations(context, Mock.Of<ICacheService>(), new FixedTimeProvider(now ?? TestData.Now));
			return await reservations.TryHoldAsync(_doctor.DoctorID, _slot.ScheduleID, appointmentId, (_, _) => State(currentHolder));
		}

		[Fact]
		public async Task AFreeSlotIsHeld_AndALiveHolderKeepsIt()
		{
			Assert.True(await HoldAsync(Guid.NewGuid(), SlotHolderState.Missing));
			Assert.False(await HoldAsync(Guid.NewGuid(), SlotHolderState.Holding));
		}

		[Fact]
		public async Task ACancelledHoldersSlotCanBeTaken()
		{
			Assert.True(await HoldAsync(Guid.NewGuid(), SlotHolderState.Missing));
			Assert.True(await HoldAsync(Guid.NewGuid(), SlotHolderState.Released));
		}

		[Fact]
		public async Task AnUnsavedHolderIsHonouredForOneMinuteOnly()
		{
			Assert.True(await HoldAsync(Guid.NewGuid(), SlotHolderState.Missing));
			Assert.False(await HoldAsync(Guid.NewGuid(), SlotHolderState.Missing, TestData.Now.AddSeconds(30)));
			Assert.True(await HoldAsync(Guid.NewGuid(), SlotHolderState.Missing, TestData.Now.AddMinutes(2)));
		}

		[Fact]
		public async Task WhenAnotherBookingSavesFirst_TheSecondIsRefused()
		{
			Assert.True(await HoldAsync(Guid.NewGuid(), SlotHolderState.Missing));
			var winner = Guid.NewGuid();

			await using var context = _doctors();
			var reservations = new SlotReservations(context, Mock.Of<ICacheService>(), new FixedTimeProvider(TestData.Now));
			var held = await reservations.TryHoldAsync(_doctor.DoctorID, _slot.ScheduleID, Guid.NewGuid(), async (holder, token) =>
			{
				if (holder == winner)
				{
					return SlotHolderState.Holding;
				}

				// While this request is deciding, another one takes the slot and changes the document's ETag.
				await using var other = _doctors();
				var doctor = await other.Doctors.SingleAsync(token);
				doctor.Schedules.Single().Hold(winner, TestData.Now);
				other.Entry(doctor).Property("_etag").CurrentValue = "changed";
				await other.SaveChangesAsync(token);
				return SlotHolderState.Released;
			});

			Assert.False(held);
			await using var check = _doctors();
			Assert.Equal(winner, (await check.Doctors.SingleAsync()).Schedules.Single().HeldByAppointmentId);
		}

		[Fact]
		public async Task Booking_ASlotWithALiveAppointmentIsRefused_AndFreedByCancelling()
		{
			var taken = new Appointment(Guid.NewGuid(), "Asha", _doctor.DoctorID, "Mehta", "Checkup", Day.ToDateTime(new TimeOnly(10, 15)), Status.Booked)
			{
				AppointmentID = Guid.NewGuid(),
			};
			var repository = new Mock<IAppointmentRepository>();
			repository.Setup(r => r.GetByDoctorFromDatabaseAsync(_doctor.DoctorID, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<Appointment> { taken });
			var command = new UpsertAppointmentCommand
			{
				PatientID = Guid.NewGuid(),
				DoctorID = _doctor.DoctorID,
				ReasonforVisit = "Checkup",
				AppointmentDateTime = Day.ToDateTime(new TimeOnly(10, 0)),
				Status = nameof(Status.Booked),
			};

			await Assert.ThrowsAsync<SlotTakenException>(() => BookAsync(repository.Object, command));

			taken.Cancel(Common.IntegrationEvents.CancelledBy.Patient, null, TestData.Now);
			Assert.NotEqual(Guid.Empty, await BookAsync(repository.Object, command));
		}

		private async Task<Guid> BookAsync(IAppointmentRepository repository, UpsertAppointmentCommand command)
		{
			var doctorClient = new Mock<IDoctorServiceClient>();
			doctorClient.Setup(c => c.GetDoctorByIdAsync(_doctor.DoctorID, It.IsAny<CancellationToken>())).ReturnsAsync(new DoctorClient.DTOs.DoctorDto
			{
				DoctorID = _doctor.DoctorID,
				Name = "Mehta",
				Schedules = [new ClientSchedule { ScheduleID = _slot.ScheduleID, Date = Day, StartTime = _slot.StartTime, EndTime = _slot.EndTime, IsAvailable = true }],
			});
			var patientClient = new Mock<IPatientServiceClient>();
			patientClient.Setup(c => c.GetPatientDataByIdAsync(command.PatientID, It.IsAny<CancellationToken>()))
				.ReturnsAsync(new PatientClient.DTOs.PatientDto { Name = "Ravi" });

			await using var context = _doctors();
			var handler = new UpsertAppointmentCommandHandler(
				Mock.Of<IMapper>(), repository, patientClient.Object, doctorClient.Object,
				new SlotReservations(context, Mock.Of<ICacheService>(), new FixedTimeProvider(TestData.Now)));
			return await handler.Handle(command, default);
		}
	}
}
