using Common.EventBus;
using Common.IntegrationEvents;
using Common.Notifications;

namespace DoctorMicroservice.IntegrationEvents
{
	/// <summary>Doctor side of AppointmentCancelled: when the patient cancelled, tell the doctor live.</summary>
	public sealed class AppointmentCancelledByPatientHandler(
		INotificationSender notifications,
		ILogger<AppointmentCancelledByPatientHandler> logger) : IIntegrationEventHandler<AppointmentCancelledIntegrationEvent>
	{
		public async Task HandleAsync(AppointmentCancelledIntegrationEvent cancelled, CancellationToken cancellationToken)
		{
			if (cancelled.CancelledBy != CancelledBy.Patient)
			{
				return;
			}

			var patient = string.IsNullOrWhiteSpace(cancelled.PatientName) ? "A patient" : cancelled.PatientName;
			var message = $"{patient} cancelled their appointment on {cancelled.AppointmentDateTime:dd MMM yyyy, HH:mm}.";
			if (!string.IsNullOrWhiteSpace(cancelled.Note))
			{
				message += $" Note: {cancelled.Note}";
			}

			await notifications.NotifyDoctorAsync(
				cancelled.DoctorId,
				new UserNotification(cancelled.Id, "AppointmentCancelled", "Appointment cancelled", message, cancelled.AppointmentId, cancelled.OccurredAtUtc),
				cancellationToken);

			logger.LogInformation("Told doctor {DoctorId} that appointment {AppointmentId} was cancelled.", cancelled.DoctorId, cancelled.AppointmentId);
		}
	}
}
