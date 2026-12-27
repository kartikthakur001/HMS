using AppointmentMicroservice.Entities;
using Common.Caching;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AppointmentMicroservice.Commands
{
	/// <summary>
	/// Saves the new status and the AppointmentCancelled event in one document write, so either both happen or neither.
	/// Publishing is the outbox dispatcher's job, which means the request never waits on (or fails because of) the broker.
	/// </summary>
	public sealed class CancelAppointmentCommandHandler(
		CosmosDbContext dbContext,
		ICacheService cacheService,
		TimeProvider timeProvider) : IRequestHandler<CancelAppointmentCommand, CancelAppointmentResult>
	{
		public async Task<CancelAppointmentResult> Handle(CancelAppointmentCommand request, CancellationToken cancellationToken)
		{
			var appointment = await dbContext.Appointments
				.FirstOrDefaultAsync(a => a.AppointmentID == request.AppointmentId, cancellationToken);
			if (appointment is null)
			{
				return CancelAppointmentResult.NotFound;
			}

			if (appointment.Status != Common.Enums.Status.Cancelled && !appointment.CanBeCancelled)
			{
				return CancelAppointmentResult.NotCancellable;
			}

			if (!appointment.Cancel(request.CancelledBy, request.Note, timeProvider.GetUtcNow().UtcDateTime))
			{
				return CancelAppointmentResult.AlreadyCancelled;
			}

			// A concurrent change to the same appointment fails here (ETag) and surfaces as a 409 via the caller; nothing is half-saved.
			await dbContext.SaveChangesAsync(cancellationToken);
			cacheService.ClearCache("appointment", appointment.AppointmentID);
			return CancelAppointmentResult.Cancelled;
		}
	}
}
