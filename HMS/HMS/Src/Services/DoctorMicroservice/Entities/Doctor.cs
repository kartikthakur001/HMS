using System.Text.Json.Serialization;

namespace DoctorMicroservice.Entities
{
	public class Doctor
	{
		public Guid DoctorID { get; set; }
		public string Name { get;  set; }
		public Specialization Specialization { get;  set; }
		public string LicenseNumber { get;  set; }
		public string ContactInfo { get;  set; }
		public string HospitalAffiliation { get;  set; }
		public Schedule? Schedule { get;  set; }

		public Doctor() { }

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

		public void AddSpecialization(Specialization specialization)
		{
			Specialization = specialization;
		}

		public void AddSchedule(Schedule schedule)
		{
			Schedule = schedule;
		}
    }
}
