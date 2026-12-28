using System.Text.Json.Serialization;
using Common.Enums;
using Common.Scheduling;

namespace DoctorMicroservice.Entities
{
	public class Doctor
	{
		public Guid DoctorID { get;  set; }
		public string? Name { get; private set; }
		public Specialization Specialization { get; private set; }
		public string? LicenseNumber { get; private set; }
		public string? ContactInfo { get; private set; }
		public string? HospitalAffiliation { get; private set; }
		// Where the affiliated hospital is, set by the admin; all null until then.
		// JsonInclude: the repository caches doctors as JSON, which would otherwise drop private setters.
		[JsonInclude]
		public double? HospitalLatitude { get; private set; }
		[JsonInclude]
		public double? HospitalLongitude { get; private set; }
		[JsonInclude]
		public string? HospitalCity { get; private set; }
		[JsonInclude]
		public string? HospitalPinCode { get; private set; }
		public List<Schedule> Schedules { get;  set; } = new List<Schedule>();

		// What a visit of each length costs, in rupees; null until the doctor sets it.
		[JsonInclude]
		public decimal? Fee20Minutes { get; private set; }
		[JsonInclude]
		public decimal? Fee40Minutes { get; private set; }

		// Both lists are absent from documents saved before this, so they're never read as null.
		private List<BlockedTime>? _blockedTimes;
		private List<SlotHold>? _holds;

		[JsonInclude]
		public List<BlockedTime> BlockedTimes
		{
			get => _blockedTimes ??= new List<BlockedTime>();
			private set => _blockedTimes = value;
		}

		/// <summary>Never sent to clients: a hold names a patient. Cached so a save from a cached copy keeps it.</summary>
		[JsonInclude]
		public List<SlotHold> Holds
		{
			get => _holds ??= new List<SlotHold>();
			private set => _holds = value;
		}

		private Doctor() { }

		public Doctor(string Name, Specialization Specialization, string LicenseNumber, string ContactInfo, string HospitalAffiliation)
		{
			// Use 'this.' to refer to the class fields
			this.Name = Name;
			this.Specialization = Specialization;
			this.LicenseNumber = LicenseNumber;
			this.ContactInfo = ContactInfo;
			this.HospitalAffiliation = HospitalAffiliation;
		}

		public void Update(string name, Specialization specialization,
				  string licenseNumber, string contactInfo, string hospitalAffiliation)
		{
			// A saved location belongs to the old hospital, so a change of hospital drops it.
			if (hospitalAffiliation != HospitalAffiliation) SetHospitalLocation(null, null, null, null);
			Name = name;
			Specialization = specialization;
			LicenseNumber = licenseNumber;
			ContactInfo = contactInfo;
			HospitalAffiliation = hospitalAffiliation;
		}
		public void SetHospitalLocation(double? latitude, double? longitude, string? city, string? pinCode)
		{
			HospitalCity = string.IsNullOrWhiteSpace(city) ? null : city.Trim();
			HospitalPinCode = string.IsNullOrWhiteSpace(pinCode) ? null : pinCode.Trim();
			HospitalLatitude = latitude;
			HospitalLongitude = longitude;
		}

		public void SetId(Guid id)
		{
			DoctorID = id;
		}

		public const string AnonymizedName = "Removed doctor";

		/// <summary>
		/// Wipes the fields that identify the person (name, licence number, contact info) and removes all schedule
		/// slots so nobody can book them. Keeps specialization and hospital affiliation.
		/// Used when a disabled doctor account is purged.
		/// </summary>
		public void Anonymize()
		{
			Name = AnonymizedName;
			LicenseNumber = null;
			ContactInfo = null;
			Schedules.Clear();
			BlockedTimes.Clear();
			Holds.Clear();
		}

		public void SetFees(decimal? fee20Minutes, decimal? fee40Minutes)
		{
			Fee20Minutes = fee20Minutes;
			Fee40Minutes = fee40Minutes;
		}

		/// <summary>Whether a visit of this length can start at this time: inside open working hours, on the visit grid and not blocked.</summary>
		public bool Offers(DateTime startsAt, int minutes)
		{
			var working = Schedules.Where(s => s.IsAvailable).Select(s => new TimeRange(s.Date, s.StartTime, s.EndTime));
			var blocked = BlockedTimes.Select(b => b.ToRange()).ToList();
			return SlotPlanner.Starts(working, blocked, minutes).Contains(startsAt);
		}

		/// <summary>Records the visit, replacing any this appointment held, and forgets holds from past days.</summary>
		public void Hold(SlotRequest request, DateTime nowUtc, DateOnly today)
		{
			Holds.RemoveAll(h => h.AppointmentID == request.AppointmentId || DateOnly.FromDateTime(h.StartsAt) < today);
			Holds.Add(new SlotHold
			{
				AppointmentID = request.AppointmentId,
				PatientID = request.PatientId,
				StartsAt = request.StartsAt,
				Minutes = request.Minutes,
				HeldSinceUtc = nowUtc,
			});
		}

		public void AddSchedule(Schedule schedule)
		{
			Schedules?.Add(schedule);
		}
	}
}
