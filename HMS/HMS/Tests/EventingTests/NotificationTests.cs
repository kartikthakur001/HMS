using System.Security.Claims;
using Common.Authorization;
using Common.IntegrationEvents;
using Common.Notifications;
using DoctorMicroservice.IntegrationEvents;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PatientMicroservice.IntegrationEvents;

namespace EventingTests
{
	public class NotificationTests
	{
		private static AppointmentCancelledIntegrationEvent Cancelled(CancelledBy by, string? note = null) => new()
		{
			AppointmentId = Guid.NewGuid(),
			PatientId = Guid.NewGuid(),
			DoctorId = Guid.NewGuid(),
			PatientName = "Asha Patel",
			DoctorName = "Mehta",
			AppointmentDateTime = new DateTime(2027, 1, 5, 10, 30, 0, DateTimeKind.Utc),
			CancelledBy = by,
			Note = note,
		};

		[Fact]
		public async Task DoctorCancels_PatientIsNotified_DoctorIsNot()
		{
			var sender = new Mock<INotificationSender>();
			var cancelled = Cancelled(CancelledBy.Doctor, "Called away");

			await new AppointmentCancelledByDoctorHandler(sender.Object, NullLogger<AppointmentCancelledByDoctorHandler>.Instance).HandleAsync(cancelled, default);
			await new AppointmentCancelledByPatientHandler(sender.Object, NullLogger<AppointmentCancelledByPatientHandler>.Instance).HandleAsync(cancelled, default);

			sender.Verify(s => s.NotifyPatientAsync(cancelled.PatientId,
				It.Is<UserNotification>(n => n.Id == cancelled.Id && n.AppointmentId == cancelled.AppointmentId
					&& n.Message == "Dr. Mehta cancelled your appointment on 05 Jan 2027, 10:30. Note: Called away"),
				It.IsAny<CancellationToken>()), Times.Once);
			sender.Verify(s => s.NotifyDoctorAsync(It.IsAny<Guid>(), It.IsAny<UserNotification>(), It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public async Task PatientCancels_DoctorIsNotified_PatientIsNot()
		{
			var sender = new Mock<INotificationSender>();
			var cancelled = Cancelled(CancelledBy.Patient);

			await new AppointmentCancelledByDoctorHandler(sender.Object, NullLogger<AppointmentCancelledByDoctorHandler>.Instance).HandleAsync(cancelled, default);
			await new AppointmentCancelledByPatientHandler(sender.Object, NullLogger<AppointmentCancelledByPatientHandler>.Instance).HandleAsync(cancelled, default);

			sender.Verify(s => s.NotifyDoctorAsync(cancelled.DoctorId,
				It.Is<UserNotification>(n => n.Message == "Asha Patel cancelled their appointment on 05 Jan 2027, 10:30."),
				It.IsAny<CancellationToken>()), Times.Once);
			sender.Verify(s => s.NotifyPatientAsync(It.IsAny<Guid>(), It.IsAny<UserNotification>(), It.IsAny<CancellationToken>()), Times.Never);
		}

		[Fact]
		public void HubGroups_ComeFromTheTokensRecordIds_Only()
		{
			var patientId = Guid.NewGuid();
			var doctorId = Guid.NewGuid();
			static ClaimsPrincipal User(params Claim[] claims) => new(new ClaimsIdentity(claims, "test"));

			Assert.Equal(new[] { $"patient:{patientId}" }, NotificationsHub.GroupsFor(User(new Claim(AppClaims.PatientId, patientId.ToString()))));
			Assert.Equal(new[] { $"doctor:{doctorId}" }, NotificationsHub.GroupsFor(User(new Claim(AppClaims.DoctorId, doctorId.ToString()))));
			Assert.Empty(NotificationsHub.GroupsFor(User(new Claim(AppClaims.Role, AppRoles.Admin))));
			Assert.Empty(NotificationsHub.GroupsFor(User(new Claim(AppClaims.PatientId, "not-a-guid"))));
		}
	}
}
