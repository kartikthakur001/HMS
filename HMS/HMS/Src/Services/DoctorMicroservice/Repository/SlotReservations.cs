using Common.Caching;
using Common.Scheduling;
using DoctorMicroservice.Entities;
using Microsoft.EntityFrameworkCore;

namespace DoctorMicroservice.Repository
{
	/// <inheritdoc cref="ISlotReservations"/>
	public sealed class SlotReservations(CosmosDbContext dbContext, ICacheService cacheService, TimeProvider timeProvider) : ISlotReservations
	{
		/// <summary>How long a hold is honoured while its appointment isn't saved yet.</summary>
		public static readonly TimeSpan PendingBookingWindow = TimeSpan.FromMinutes(1);

		private const int Attempts = 3;

		public async Task<bool> TryHoldAsync(
			Guid doctorId,
			Guid scheduleId,
			Guid appointmentId,
			Func<Guid, CancellationToken, Task<SlotHolderState>> holderState,
			CancellationToken cancellationToken = default)
		{
			for (var attempt = 0; attempt < Attempts; attempt++)
			{
				// Each attempt needs the stored document and its current ETag, so the cache and tracker are skipped.
				dbContext.ChangeTracker.Clear();
				var doctor = await dbContext.Doctors.FirstOrDefaultAsync(d => d.DoctorID == doctorId, cancellationToken);
				var slot = doctor?.Schedules.FirstOrDefault(s => s.ScheduleID == scheduleId);
				if (slot is null)
				{
					return false;
				}

				var now = timeProvider.GetUtcNow().UtcDateTime;
				if (slot.HeldByAppointmentId is Guid holder && holder != appointmentId)
				{
					var state = await holderState(holder, cancellationToken);
					var stillBeingSaved = state == SlotHolderState.Missing && now - slot.HeldSinceUtc < PendingBookingWindow;
					if (state == SlotHolderState.Holding || stillBeingSaved)
					{
						return false;
					}
				}

				slot.Hold(appointmentId, now);
				// The hold sits on an owned record; marking the doctor changed makes the save check the document's ETag.
				dbContext.Entry(doctor!).State = EntityState.Modified;
				try
				{
					await dbContext.SaveChangesAsync(cancellationToken);
					cacheService.ClearCache("doctor", doctorId);
					return true;
				}
				catch (DbUpdateConcurrencyException)
				{
					// Someone else wrote the doctor first. Read again and decide on what they saved.
				}
			}

			return false;
		}
	}
}
