using System.Net;
using System.Net.Http.Json;

namespace HostingTests
{
	/// <summary>
	/// The reads each role's screens make, over HTTP, each made twice. The first fills the cache and the second is
	/// answered from it: PR 34 passed the first and failed the second. Runs before every deploy.
	/// </summary>
	public sealed class ScreenReadTests : IDisposable
	{
		private static readonly DateOnly Day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);
		private static readonly DateTime TenOClock = Day.ToDateTime(new TimeOnly(10, 0));

		private readonly MonoApp _app = new();

		public void Dispose() => _app.Dispose();

		[Fact]
		public async Task EveryScreensReads_WorkFromTheDatabaseAndFromTheCache()
		{
			var (doctor, doctorId) = await _app.SignInDoctorAsync(Day);
			var (patient, patientId) = await _app.SignUpPatientAsync();
			var admin = await _app.SignInAdminAsync();
			var appointmentId = await (await BookAsync(patient, patientId, doctorId)).Content.ReadFromJsonAsync<Guid>();

			var patientRecord = $"/Patients/{patientId}/GetPatientDataByIdAsync";
			var doctorRecord = $"/Doctors/{doctorId}/GetDoctorByIdAsync";
			var appointmentRecord = $"/Appointments/{appointmentId}/GetAppointmentByIdAsync";
			(string Role, HttpClient Client, string Path, string Shows)[] reads =
			[
				("patient", patient, patientRecord, "Asha Verma"),
				("patient", patient, "/Doctors/GetAllDoctorsAsync", "Mehta"),
				("patient", patient, "/Appointments/GetAllAppointmentsAsync", "Checkup"),
				("patient", patient, $"/Appointments/SlotsAsync?doctorId={doctorId}&patientId={patientId}", "startsAt"),
				("doctor", doctor, doctorRecord, "Mehta"),
				("doctor", doctor, "/Patients/GetAllPatientsDataAsync", "Asha Verma"),
				("doctor", doctor, patientRecord, "Asha Verma"),
				("doctor", doctor, appointmentRecord, "Checkup"),
				("admin", admin, "/Patients/GetAllPatientsDataAsync", "Asha Verma"),
				("admin", admin, "/Doctors/GetAllDoctorsAsync", "Mehta"),
				("admin", admin, "/Appointments/GetAllAppointmentsAsync", "Checkup"),
				("admin", admin, "/Auth/UsersAsync", "asha@example.com"),
			];

			var failures = new List<string>();
			foreach (var (role, client, path, shows) in reads)
			{
				foreach (var attempt in new[] { "first", "second" })
				{
					var response = await client.GetAsync(path);
					var body = await response.Content.ReadAsStringAsync();
					if (response.StatusCode != HttpStatusCode.OK || !body.Contains(shows))
					{
						failures.Add($"{role}, {attempt} GET {path}: {(int)response.StatusCode} {body}");
					}
				}
			}

			Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
		}

		[Fact]
		public async Task BookingATimeTheDoctorHasJustBlocked_IsAConflictThatSaysWhy()
		{
			var (doctor, doctorId) = await _app.SignInDoctorAsync(Day);
			var (patient, patientId) = await _app.SignUpPatientAsync();
			var slots = await patient.GetStringAsync($"/Appointments/SlotsAsync?doctorId={doctorId}&patientId={patientId}");
			Assert.Contains("startsAt", slots);

			var blocked = await doctor.PostAsJsonAsync("/Doctors/BlockedTimesAsync", new { doctorId, date = Day });
			blocked.EnsureSuccessStatusCode();
			var refused = await BookAsync(patient, patientId, doctorId);

			Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
			Assert.Contains("isn't available at that time", await refused.Content.ReadAsStringAsync());
		}

		private static Task<HttpResponseMessage> BookAsync(HttpClient patient, Guid patientId, Guid doctorId) =>
			patient.PostAsJsonAsync("/Appointments/FixAppointmentAsync", new
			{
				patientID = patientId,
				doctorID = doctorId,
				reasonforVisit = "Checkup",
				appointmentDateTime = TenOClock,
				status = "Booked",
			});
	}
}
