using System.Text.Json;
using AppointmentMicroservice.Commands;
using AppointmentMicroservice.Entities;
using Common.Caching;
using Common.Enums;
using Common.EventBus;
using Common.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace EventingTests
{
	public class AppointmentCancellationTests
	{
		[Fact]
		public void Cancel_SetsStatusAndRaisesOneEventInTheSameDocument()
		{
			var appointment = TestData.Booked();

			Assert.True(appointment.Cancel(CancelledBy.Doctor, "  Called away for surgery ", TestData.Now));

			Assert.Equal(Status.Cancelled, appointment.Status);
			Assert.Equal(CancelledBy.Doctor, appointment.CancelledBy);
			Assert.Equal(TestData.Now, appointment.CancelledAtUtc);
			Assert.Equal("Called away for surgery", appointment.CancellationNote);
			Assert.True(appointment.HasPendingEvents);

			var pending = Assert.Single(appointment.PendingEvents);
			Assert.Equal(nameof(AppointmentCancelledIntegrationEvent), pending.Name);
			var raised = JsonSerializer.Deserialize<AppointmentCancelledIntegrationEvent>(pending.Payload, EventEnvelope.SerializerOptions)!;
			Assert.Equal(pending.Id, raised.Id);
			Assert.Equal(appointment.AppointmentID, raised.AppointmentId);
			Assert.Equal(appointment.PatientID, raised.PatientId);
			Assert.Equal(appointment.DoctorID, raised.DoctorId);
			Assert.Equal(CancelledBy.Doctor, raised.CancelledBy);
		}

		[Fact]
		public void Event_NeverCarriesTheReasonForTheVisit()
		{
			var appointment = TestData.Booked();
			appointment.Cancel(CancelledBy.Doctor, null, TestData.Now);

			Assert.DoesNotContain("Follow-up", appointment.PendingEvents[0].Payload);
		}

		[Fact]
		public void CancelTwice_RaisesNothingTheSecondTime()
		{
			var appointment = TestData.Booked();
			appointment.Cancel(CancelledBy.Patient, null, TestData.Now);

			Assert.False(appointment.Cancel(CancelledBy.Doctor, null, TestData.Now.AddMinutes(1)));
			Assert.Single(appointment.PendingEvents);
			Assert.Equal(CancelledBy.Patient, appointment.CancelledBy);
		}

		[Theory]
		[InlineData(Status.InConsultation)]
		[InlineData(Status.Gone)]
		[InlineData(Status.Noshow)]
		public void PastOrInProgressAppointments_CantBeCancelled(Status status)
		{
			var appointment = TestData.Booked(status);

			Assert.Throws<InvalidOperationException>(() => appointment.Cancel(CancelledBy.Doctor, null, TestData.Now));
			Assert.False(appointment.HasPendingEvents);
		}

		[Fact]
		public void MarkPublished_RemovesOnlyThatEvent()
		{
			var appointment = TestData.Booked();
			appointment.Cancel(CancelledBy.Doctor, null, TestData.Now);
			var id = appointment.PendingEvents[0].Id;

			appointment.MarkPublished(Guid.NewGuid());
			Assert.True(appointment.HasPendingEvents);

			appointment.MarkPublished(id);
			Assert.Empty(appointment.PendingEvents);
			Assert.False(appointment.HasPendingEvents);
		}

		[Fact]
		public async Task Handler_SavesStatusAndEventTogether_AndClearsTheCache()
		{
			var database = TestData.NewDatabase();
			var appointment = await TestData.SaveAsync(database, TestData.Booked());
			var cache = new Mock<ICacheService>();

			await using (var context = database())
			{
				var handler = new CancelAppointmentCommandHandler(context, cache.Object, new FixedTimeProvider(TestData.Now));
				var result = await handler.Handle(new CancelAppointmentCommand { AppointmentId = appointment.AppointmentID, CancelledBy = CancelledBy.Doctor }, default);
				Assert.Equal(CancelAppointmentResult.Cancelled, result);
			}

			await using (var context = database())
			{
				var saved = await context.Appointments.SingleAsync();
				Assert.Equal(Status.Cancelled, saved.Status);
				Assert.True(saved.HasPendingEvents);
				Assert.Single(saved.PendingEvents);
			}
			cache.Verify(c => c.ClearCache("appointment", appointment.AppointmentID), Times.Once);
		}

		[Fact]
		public async Task Handler_RepeatOrMissingOrPast_ChangesNothing()
		{
			var database = TestData.NewDatabase();
			var booked = await TestData.SaveAsync(database, TestData.Booked());
			var past = await TestData.SaveAsync(database, TestData.Booked(Status.Gone));

			async Task<CancelAppointmentResult> CancelAsync(Guid id)
			{
				await using var context = database();
				var handler = new CancelAppointmentCommandHandler(context, Mock.Of<ICacheService>(), new FixedTimeProvider(TestData.Now));
				return await handler.Handle(new CancelAppointmentCommand { AppointmentId = id, CancelledBy = CancelledBy.Patient }, default);
			}

			Assert.Equal(CancelAppointmentResult.Cancelled, await CancelAsync(booked.AppointmentID));
			Assert.Equal(CancelAppointmentResult.AlreadyCancelled, await CancelAsync(booked.AppointmentID));
			Assert.Equal(CancelAppointmentResult.NotFound, await CancelAsync(Guid.NewGuid()));
			Assert.Equal(CancelAppointmentResult.NotCancellable, await CancelAsync(past.AppointmentID));

			await using var check = database();
			Assert.Single((await check.Appointments.SingleAsync(a => a.AppointmentID == booked.AppointmentID)).PendingEvents);
			Assert.Equal(Status.Gone, (await check.Appointments.SingleAsync(a => a.AppointmentID == past.AppointmentID)).Status);
		}

		[Fact]
		public void CachedCopy_KeepsCancellationDetails_ButNeverTheOutbox()
		{
			var appointment = TestData.Booked();
			appointment.Cancel(CancelledBy.Doctor, "Unwell", TestData.Now);

			// The repository caches appointments as System.Text.Json in Redis.
			var copy = JsonSerializer.Deserialize<Appointment>(JsonSerializer.Serialize(appointment))!;

			Assert.Equal(CancelledBy.Doctor, copy.CancelledBy);
			Assert.Equal("Unwell", copy.CancellationNote);
			Assert.Empty(copy.PendingEvents);
		}

		[Theory]
		[InlineData("Cancelled")]
		[InlineData("cancelled")]
		public void Upsert_CantSetCancelledDirectly(string status)
		{
			var command = new UpsertAppointmentCommand { PatientID = Guid.NewGuid(), DoctorID = Guid.NewGuid(), ReasonforVisit = "x", AppointmentDateTime = TestData.Now, Status = status };

			var result = new UpsertAppointmentCommandValidator().Validate(command);

			Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("cancel endpoint"));
		}

		[Fact]
		public void Note_IsLimitedTo200Characters()
		{
			Assert.False(new CancelAppointmentRequestValidator().Validate(new CancelAppointmentRequest { Note = new string('x', 201) }).IsValid);
			Assert.True(new CancelAppointmentRequestValidator().Validate(new CancelAppointmentRequest { Note = new string('x', 200) }).IsValid);
		}
	}
}
