using AppointmentMicroservice.Commands;
using AppointmentMicroservice.Controllers;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Queries;
using Common.Authorization;
using Common.IntegrationEvents;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace AuthorizationTests
{
	public class AppointmentOwnershipTests
	{
		private static readonly Guid PatientA = Guid.NewGuid();
		private static readonly Guid PatientB = Guid.NewGuid();
		private static readonly Guid DoctorX = Guid.NewGuid();
		private static readonly Guid DoctorY = Guid.NewGuid();

		private static readonly AppointmentDto AwithX = new() { AppointmentID = Guid.NewGuid(), PatientID = PatientA, DoctorID = DoctorX };
		private static readonly AppointmentDto BwithY = new() { AppointmentID = Guid.NewGuid(), PatientID = PatientB, DoctorID = DoctorY };

		private readonly Mock<IMediator> _mediator = new();
		private readonly Mock<IDisabledRecordLookup> _disabled = new();

		public AppointmentOwnershipTests()
		{
			_mediator.Setup(m => m.Send(It.IsAny<GetAllAppointmentsQuery>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(new List<AppointmentDto> { AwithX, BwithY });
			_mediator.Setup(m => m.Send(It.Is<GetAppointmentQuery>(q => q.AppointmentId == AwithX.AppointmentID), It.IsAny<CancellationToken>()))
				.ReturnsAsync(AwithX);
			_disabled.Setup(d => d.GetDisabledDoctorIdsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<Guid>());
		}

		private AppointmentController Controller() => new(_mediator.Object, _disabled.Object);

		[Fact]
		public async Task List_AdminSeesAll_PatientAndDoctorSeeOnlyTheirOwn()
		{
			Assert.Equal(2, (await Controller().As(TestPrincipals.Admin()).GetAllAppointmentsAsync()).Count);
			Assert.Equal(AwithX, Assert.Single(await Controller().As(TestPrincipals.Patient(PatientA)).GetAllAppointmentsAsync()));
			Assert.Equal(BwithY, Assert.Single(await Controller().As(TestPrincipals.Doctor(DoctorY)).GetAllAppointmentsAsync()));
		}

		[Fact]
		public async Task List_AnUnlinkedPatientSeesNothing()
		{
			Assert.Empty(await Controller().As(TestPrincipals.Patient(patientId: null)).GetAllAppointmentsAsync());
		}

		[Fact]
		public async Task View_OtherPeoplesAppointmentIsForbidden()
		{
			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Patient(PatientA)).GetAppointmentByIdAsync(AwithX.AppointmentID));
			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Patient(PatientB)).GetAppointmentByIdAsync(AwithX.AppointmentID));
			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Doctor(DoctorY)).GetAppointmentByIdAsync(AwithX.AppointmentID));
			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Admin()).GetAppointmentByIdAsync(AwithX.AppointmentID));
		}

		[Fact]
		public async Task Book_OnlyForYourOwnPatientRecord()
		{
			var forSelf = NewBooking(PatientA, DoctorX);
			var forOther = NewBooking(PatientB, DoctorX);

			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Patient(PatientA)).FixAppointmentAsync(forSelf));
			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Patient(PatientA)).FixAppointmentAsync(forOther));
		}

		[Fact]
		public async Task Book_IsRefusedWithADisabledDoctor()
		{
			_disabled.Setup(d => d.GetDisabledDoctorIdsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<Guid> { DoctorX });

			Assert.IsType<BadRequestObjectResult>(await Controller().As(TestPrincipals.Patient(PatientA)).FixAppointmentAsync(NewBooking(PatientA, DoctorX)));
			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Patient(PatientA)).FixAppointmentAsync(NewBooking(PatientA, DoctorY)));
			_mediator.Verify(m => m.Send(It.Is<UpsertAppointmentCommand>(c => c.DoctorID == DoctorX), It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public async Task Update_OnlyTheAppointmentsDoctor_AndNotToAnotherDoctor()
		{
			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Doctor(DoctorX)).UpdateAppointmentAsync(AwithX.AppointmentID, NewBooking(PatientA, DoctorX)));
			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Doctor(DoctorY)).UpdateAppointmentAsync(AwithX.AppointmentID, NewBooking(PatientA, DoctorY)));
			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Doctor(DoctorX)).UpdateAppointmentAsync(AwithX.AppointmentID, NewBooking(PatientA, DoctorY)));
		}

		[Fact]
		public async Task Update_CannotMoveTheAppointmentToAnotherPatient()
		{
			var result = await Controller().As(TestPrincipals.Doctor(DoctorX)).UpdateAppointmentAsync(AwithX.AppointmentID, NewBooking(PatientB, DoctorX));

			Assert.IsType<ForbidResult>(result);
			_mediator.Verify(m => m.Send(It.IsAny<UpsertAppointmentCommand>(), It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public async Task Cancel_ByItsPatientOrDoctorOnly()
		{
			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Patient(PatientA)).DeleteAppointmentAsync(AwithX.AppointmentID));
			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Doctor(DoctorX)).DeleteAppointmentAsync(AwithX.AppointmentID));
			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Patient(PatientB)).DeleteAppointmentAsync(AwithX.AppointmentID));
			_mediator.Verify(m => m.Send(It.IsAny<DeleteAppointmentCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
		}

		private static UpsertAppointmentCommand NewBooking(Guid patientId, Guid doctorId) => new()
		{
			PatientID = patientId,
			DoctorID = doctorId,
			ReasonforVisit = "Checkup",
			AppointmentDateTime = DateTime.UtcNow.AddDays(1),
		};
	
		[Fact]
		public async Task Cancel_WhoCancelledComesFromTheToken_AndStrangersAreForbidden()
		{
			_mediator.Setup(m => m.Send(It.IsAny<CancelAppointmentCommand>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(CancelAppointmentResult.Cancelled);

			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Patient(PatientB)).CancelAppointmentAsync(AwithX.AppointmentID, null));
			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Doctor(DoctorY)).CancelAppointmentAsync(AwithX.AppointmentID, null));
			Assert.IsType<ForbidResult>(await Controller().As(TestPrincipals.Admin()).CancelAppointmentAsync(AwithX.AppointmentID, null));

			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Doctor(DoctorX)).CancelAppointmentAsync(AwithX.AppointmentID, new CancelAppointmentRequest { Note = "Unwell" }));
			_mediator.Verify(m => m.Send(It.Is<CancelAppointmentCommand>(c => c.CancelledBy == CancelledBy.Doctor && c.Note == "Unwell"), It.IsAny<CancellationToken>()), Times.Once);

			Assert.IsType<OkObjectResult>(await Controller().As(TestPrincipals.Patient(PatientA)).CancelAppointmentAsync(AwithX.AppointmentID, null));
			_mediator.Verify(m => m.Send(It.Is<CancelAppointmentCommand>(c => c.CancelledBy == CancelledBy.Patient), It.IsAny<CancellationToken>()), Times.Once);
		}

		[Fact]
		public async Task Cancel_PastAppointmentIsABadRequest()
		{
			_mediator.Setup(m => m.Send(It.IsAny<CancelAppointmentCommand>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync(CancelAppointmentResult.NotCancellable);

			Assert.IsType<BadRequestObjectResult>(await Controller().As(TestPrincipals.Patient(PatientA)).CancelAppointmentAsync(AwithX.AppointmentID, null));
		}
	}
}
