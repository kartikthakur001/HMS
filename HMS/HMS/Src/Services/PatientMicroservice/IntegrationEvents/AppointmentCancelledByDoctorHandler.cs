using Common.EventBus;
using Common.IntegrationEvents;
using Common.Notifications;

namespace PatientMicroservice.IntegrationEvents
{
	/// <summary>Patient side of AppointmentCancelled: when the doctor cancelled, tell the patient live.</summary>
	public sealed class AppointmentCancelledByDoctorHandler(
		INotificationSender notifications,
		ILogger<AppointmentCancelledByDoctorHandler> logger) : IIntegrationEventHandler<AppointmentCancelledIntegrationEvent>
	{
		public async Task HandleAsync(AppointmentCancelledIntegrationEvent cancelled, CancellationToken cancellationToken)
		{
			if (cancelled.CancelledBy != CancelledBy.Doctor)
			{
				return;
			}

			var doctor = string.IsNullOrWhiteSpace(cancelled.DoctorName) ? "Your doctor" : $"Dr. {cancelled.DoctorName}";
			var message = $"{doctor} cancelled your appointment on {cancelled.AppointmentDateTime:dd MMM yyyy, HH:mm}.";
			if (!string.IsNullOrWhiteSpace(cancelled.Note))
			{
				message += $" Note: {cancelled.Note}";
			}

			// The event id doubles as the notice id, so the browser can drop a duplicate delivery.
			await notifications.NotifyPatientAsync(
				cancelled.PatientId,
				new UserNotification(cancelled.Id, "AppointmentCancelled", "Appointment cancelled", message, cancelled.AppointmentId, cancelled.OccurredAtUtc),
				cancellationToken);

			logger.LogInformation("Told patient {PatientId} that appointment {AppointmentId} was cancelled.", cancelled.PatientId, cancelled.AppointmentId);
		}
	}
}
