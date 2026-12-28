using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Repository;
using Common.Caching;
using Common.Enums;
using Common.Scheduling;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace EventingTests
{
	/// <summary>Doctors and appointments are read back from the cache as JSON, so every stored field must survive it.</summary>
	public class SchedulingCacheReadTests
	{
		private readonly CacheService _cache = new(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));

		[Fact]
		public async Task A_cached_doctor_keeps_prices_blocked_time_and_holds()
		{
			var stored = new Doctor("Mehta", Specialization.Cardiology, "L-1", "9999999999", "City Care") { DoctorID = Guid.NewGuid() };
			stored.SetFees(500, 900);
			stored.BlockedTimes.Add(new BlockedTime { BlockedTimeID = Guid.NewGuid(), Date = new DateOnly(2027, 1, 5) });
			stored.Hold(new SlotRequest(Guid.NewGuid(), Guid.NewGuid(), new DateTime(2027, 1, 6, 10, 0, 0), 40), TestData.Now, new DateOnly(2026, 12, 27));
			await _cache.SetCacheDataAsync($"doctor:{stored.DoctorID}", System.Text.Json.JsonSerializer.Serialize(stored));
			// The database is not touched on a cache hit, so none is needed here.
			var repository = new DoctorRepository(null!, null!, _cache);

			var read = await repository.GetByDoctorIdAsync(stored.DoctorID);

			Assert.Equivalent(stored, read, strict: true);
		}

		[Fact]
		public async Task A_doctor_cached_before_booking_rules_still_reads()
		{
			var id = Guid.NewGuid();
			var old = $$"""{"DoctorID":"{{id}}","Name":"Mehta","Specialization":0,"LicenseNumber":"L-1","ContactInfo":"9","HospitalAffiliation":"City Care","Schedules":[]}""";
			await _cache.SetCacheDataAsync($"doctor:{id}", old);

			var read = await new DoctorRepository(null!, null!, _cache).GetByDoctorIdAsync(id);

			Assert.Null(read!.Fee20Minutes);
			Assert.Empty(read.BlockedTimes);
			Assert.Empty(read.Holds);
		}

		[Fact]
		public async Task A_cached_appointment_keeps_its_length_and_fee()
		{
			var stored = TestData.Booked();
			stored.SetDuration(40);
			stored.SetFee(900);
			await _cache.SetCacheDataAsync($"appointment:{stored.AppointmentID}", System.Text.Json.JsonSerializer.Serialize(stored));
			var repository = new AppointmentRepository(null!, _cache);

			var read = await repository.GetByAppointmentIdAsync(stored.AppointmentID);

			Assert.Equal(40, read!.DurationMinutes);
			Assert.Equal(900m, read.Fee);
		}
	}
}
