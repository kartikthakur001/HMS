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
			Name = name;
			Specialization = specialization;
			LicenseNumber = licenseNumber;
			ContactInfo = contactInfo;
			HospitalAffiliation = hospitalAffiliation;
		}
		public void SetId(Guid id)
		{
			DoctorID = id;
		}

		public void AddSchedule(Schedule schedule)
		{
			Schedules?.Add(schedule);
		}
	}
}
