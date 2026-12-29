using System.Text.Json;
using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Repository;
using Common.Caching;
using Common.Enums;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

namespace Hms.Hosting.Health
{
	/// <summary>
	/// Puts a made-up patient, doctor and appointment in the real cache and reads each back through its repository.
	/// PR 34 broke exactly this: the first read of a patient worked and filled the cache, and every later one threw.
	/// </summary>
	/// <remarks>
	/// Nothing is written to the database and no real record is read. The entries use one fixed id, so they are
	/// overwritten each time and expire after an hour.
	/// </remarks>
	public sealed class CachedRecordsHealthCheck(
		ICacheService cache,
		IPatientRepository patients,
		IDoctorRepository doctors,
		IAppointmentRepository appointments) : IHealthCheck
	{
		private static readonly Guid ProbeId = new("00000000-0000-0000-0000-00000000c4ec");
		private const string ProbeName = "Health check";

		public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
		{
			await StoreAsync("patient", NewPatient(), cancellationToken);
			await StoreAsync("doctor", NewDoctor(), cancellationToken);
			await StoreAsync("appointment", NewAppointment(), cancellationToken);

			// A field lost on the way back is as broken as an exception, so the names are compared too.
			var lost = new List<string>();
			if ((await patients.GetByPatientIdAsync(ProbeId, cancellationToken))?.Name != ProbeName) lost.Add("patient");
			if ((await doctors.GetByDoctorIdAsync(ProbeId, cancellationToken))?.Name != ProbeName) lost.Add("doctor");
			if ((await appointments.GetByAppointmentIdAsync(ProbeId, cancellationToken))?.PatientName != ProbeName) lost.Add("appointment");

			return lost.Count == 0
				? HealthCheckResult.Healthy()
				: HealthCheckResult.Unhealthy($"Read back from the cache without its data: {string.Join(", ", lost)}.");
		}

		// Same key and same double encoding as the repositories use when they fill the cache.
		private Task StoreAsync<T>(string service, T record, CancellationToken cancellationToken) =>
			cache.SetCacheDataAsync($"{service}:{ProbeId}", JsonSerializer.Serialize(record), cancellationToken);

		private static Patient NewPatient() => new(new PatientDetails
		{
			Name = ProbeName,
			DateOfBirth = new DateOnly(2000, 1, 1),
			Gender = default,
			ContactNumber = string.Empty,
			Email = string.Empty,
			Address = string.Empty,
			EmergencyContact = string.Empty,
			MedicalHistory = string.Empty,
			Allergies = string.Empty,
			BloodType = default,
		})
		{
			PatientId = ProbeId,
		};

		private static Doctor NewDoctor() =>
			new(ProbeName, default, string.Empty, string.Empty, string.Empty) { DoctorID = ProbeId };

		private static Appointment NewAppointment() =>
			new(ProbeId, ProbeName, ProbeId, ProbeName, string.Empty, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), Status.NotBooked) { AppointmentID = ProbeId };
	}
}
