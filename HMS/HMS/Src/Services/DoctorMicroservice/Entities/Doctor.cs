using System.Text.Json.Serialization;
using Common.Enums;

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
		}

		public void AddSchedule(Schedule schedule)
		{
			Schedules?.Add(schedule);
		}
	}
}
