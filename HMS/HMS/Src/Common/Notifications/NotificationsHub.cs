using Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Common.Notifications
{
	/// <summary>
	/// Live notices for signed-in users, at <see cref="Path"/>. The server only pushes; clients call nothing.
	/// On connect, a connection joins one group per record its token acts for (patient and/or doctor),
	/// so a notice reaches every open tab of that person and nobody else.
	/// </summary>
	[Authorize]
	public sealed class NotificationsHub : Hub
	{
		public const string Path = "/hubs/notifications";

		/// <summary>Client method that receives a <see cref="UserNotification"/>.</summary>
		public const string ClientMethod = "notification";

		public static string PatientGroup(Guid patientId) => $"patient:{patientId}";

		public static string DoctorGroup(Guid doctorId) => $"doctor:{doctorId}";

		/// <summary>Groups for the claims in a token. Ids that aren't GUIDs are ignored.</summary>
		public static IEnumerable<string> GroupsFor(System.Security.Claims.ClaimsPrincipal user)
		{
			if (Guid.TryParse(user.FindFirst(AppClaims.PatientId)?.Value, out var patientId))
			{
				yield return PatientGroup(patientId);
			}

			if (Guid.TryParse(user.FindFirst(AppClaims.DoctorId)?.Value, out var doctorId))
			{
				yield return DoctorGroup(doctorId);
			}
		}

		public override async Task OnConnectedAsync()
		{
			foreach (var group in GroupsFor(Context.User!))
			{
				await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
			}
			await base.OnConnectedAsync();
		}
	}

	/// <summary>What the browser receives. <see cref="Id"/> is the event id, so a duplicate delivery can be ignored by the client.</summary>
	public sealed record UserNotification(Guid Id, string Kind, string Title, string Message, Guid? AppointmentId, DateTime OccurredAtUtc);

	public interface INotificationSender
	{
		Task NotifyPatientAsync(Guid patientId, UserNotification notification, CancellationToken cancellationToken);

		Task NotifyDoctorAsync(Guid doctorId, UserNotification notification, CancellationToken cancellationToken);
	}

	/// <summary>
	/// Sends through SignalR. A person with no open connection simply doesn't get the live notice;
	/// the appointment itself still shows as cancelled the next time they load it.
	/// </summary>
	public sealed class SignalRNotificationSender(IHubContext<NotificationsHub> hub) : INotificationSender
	{
		public Task NotifyPatientAsync(Guid patientId, UserNotification notification, CancellationToken cancellationToken) =>
			hub.Clients.Group(NotificationsHub.PatientGroup(patientId)).SendAsync(NotificationsHub.ClientMethod, notification, cancellationToken);

		public Task NotifyDoctorAsync(Guid doctorId, UserNotification notification, CancellationToken cancellationToken) =>
			hub.Clients.Group(NotificationsHub.DoctorGroup(doctorId)).SendAsync(NotificationsHub.ClientMethod, notification, cancellationToken);
	}
}
