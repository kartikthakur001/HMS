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

		// Every booking with a doctor writes the same document, so allow for a few writers ahead of this one.
		private const int Attempts = 5;

		public async Task<SlotHoldResult> TryHoldAsync(
			Guid doctorId,
			SlotRequest request,
			Func<Guid, DateTime, CancellationToken, Task<SlotHolderState>> holderState,
			CancellationToken cancellationToken = default)
		{
			for (var attempt = 0; attempt < Attempts; attempt++)
			{
				// Each attempt needs the stored document and its current ETag, so the cache and tracker are skipped.
				dbContext.ChangeTracker.Clear();
				var doctor = await dbContext.Doctors.FirstOrDefaultAsync(d => d.DoctorID == doctorId, cancellationToken);
				// Checked against the stored document, so time blocked a moment ago is refused.
				if (doctor is null || !doctor.Offers(request.StartsAt, request.Minutes))
				{
					return SlotHoldResult.SlotTaken;
				}

				var now = timeProvider.GetUtcNow().UtcDateTime;
				var refusal = await ClearTheWayAsync(doctor, request, now, holderState, cancellationToken);
				if (refusal is not null)
				{
					return refusal.Value;
				}

				doctor.Hold(request, now, ClinicClock.Today(timeProvider));
				// The hold sits on an owned record; marking the doctor changed makes the save check the document's ETag.
				dbContext.Entry(doctor).State = EntityState.Modified;
				try
				{
					await dbContext.SaveChangesAsync(cancellationToken);
					cacheService.ClearCache("doctor", doctorId);
					return SlotHoldResult.Held;
				}
				catch (DbUpdateConcurrencyException)
				{
					// Someone else wrote the doctor first. Read again and decide on what they saved.
				}
			}

			return SlotHoldResult.SlotTaken;
		}

		/// <summary>Drops holds that are no longer live and returns why the request can't go ahead, or null if it can.</summary>
		private static async Task<SlotHoldResult?> ClearTheWayAsync(
			Doctor doctor,
			SlotRequest request,
			DateTime nowUtc,
			Func<Guid, DateTime, CancellationToken, Task<SlotHolderState>> holderState,
			CancellationToken cancellationToken)
		{
			var inTheWay = doctor.Holds
				.Where(h => h.AppointmentID != request.AppointmentId)
				.Where(h => Clashes(h, request) || IsSamePatientSameDay(h, request))
				.ToList();

			foreach (var hold in inTheWay)
			{
				var state = await holderState(hold.AppointmentID, hold.StartsAt, cancellationToken);
				var stillBeingSaved = state == SlotHolderState.Missing && nowUtc - hold.HeldSinceUtc < PendingBookingWindow;
				if (state == SlotHolderState.Holding || stillBeingSaved)
				{
					return Clashes(hold, request) ? SlotHoldResult.SlotTaken : SlotHoldResult.PatientAlreadyBooked;
				}

				doctor.Holds.Remove(hold);
			}

			return null;
		}

		private static bool Clashes(SlotHold hold, SlotRequest request) =>
			SlotPlanner.Clashes(hold.StartsAt, hold.Minutes, request.StartsAt, request.Minutes);

		private static bool IsSamePatientSameDay(SlotHold hold, SlotRequest request) =>
			hold.PatientID == request.PatientId && hold.StartsAt.Date == request.StartsAt.Date;
	}
}
