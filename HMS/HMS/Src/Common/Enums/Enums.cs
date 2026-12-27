namespace Common.Enums
{
	public enum Specialization
	{
		/// <summary>
		/// Cardiology is a specialized branch of medicine that focuses on the diagnosis,
		///  treatment, and prevention of disorders related to the heart and cardiovascular system.
		/// </summary>
		Cardiology = 1,
		/// <summary>
		/// Neurology is the medical specialty focused on diagnosing and treating disorders of the nervous system,
		/// which includes the brain, spinal cord, and peripheral nerves.
		/// </summary>
		Neurology = 2,
		/// <summary>
		/// Dermatology is the branch of medicine that focuses on the diagnosis and treatment of conditions affecting the skin,
		/// hair, nails, and mucous membranes.
		/// </summary>
		Dermatology = 3,
		/// <summary>
		/// Pediatrics is the branch of medicine that focuses on the health and medical care of infants,
		/// children, adolescents, and young adults, typically up to the age of 21.
		/// </summary>
		Pediatrics = 4,
		/// <summary>
		/// General practice is a medical specialty that provides comprehensive primary care to individuals and families,
		/// focusing on overall health and well-being.
		/// </summary>
		GeneralPractice = 5,
		/// <summary>
		/// Psychiatry is a medical specialty focused on the diagnosis, treatment, and prevention of mental, emotional, and behavioral disorders.
		/// </summary>
		Psychiatry = 6,
		/// <summary>
		/// Obstetrics and gynecology (often abbreviated as OB/GYN) is a medical specialty that encompasses two key areas: obstetrics, which focuses on pregnancy, childbirth,
		///  and the postpartum period, and gynecology, which deals with the health of the female reproductive system.
		/// </summary>
		ObstetricsandGynecology = 7
	}

	public enum Status
	{
		/// <summary>
		/// The appointment is booked.
		/// </summary>
		Booked = 1,

		/// <summary>
		/// The appointment is waiting.
		/// </summary>
		Waiting = 2,

		/// <summary>
		/// The appointment is in consultation.
		/// </summary>
		InConsultation = 3,

		/// <summary>
		/// The appointment was a no-show.
		/// </summary>
		Noshow = 4,

		/// <summary>
		/// The appointment is gone.
		/// </summary>
		Gone = 5,

		/// <summary>
		/// The appointment is not booked.
		/// </summary>
		NotBooked = 6,

		/// <summary>
		/// The patient or the doctor cancelled the appointment. Set only through the cancel endpoint, which notifies the other party.
		/// </summary>
		Cancelled = 7
	}

	public enum DosageInstruction
	{
		/// <summary>
		/// Once a Day. You must take medicine once a day at the same time.
		/// </summary>
		OD = 1,
		/// <summary>
		/// Twice a Day. You must take medicine two times a day at the same time.
		/// </summary>
		BD = 2,
		/// <summary>
		/// Three Times a Day. You must take medicine three times a day at regular intervals.
		/// </summary>
		TDS = 3,
		/// <summary>
		/// As Needed. You must take medicine only when you need it.
		/// </summary>
		SOS = 4,
		/// <summary>
		/// At Bedtime. You must take medicine at night before bed.
		/// </summary>
		HS = 5
	}

	public enum BloodType
	{
		/// <summary>
		/// A+ BloodType
		/// </summary>
		A_Positive = 1,
		/// <summary>
		/// A- BloodType
		/// </summary>
		A_Negative = 2,
		/// <summary>
		/// B+ BloodType
		/// </summary>
		B_Positive = 3,
		/// <summary>
		/// B- BloodType
		/// </summary>
		B_Negative = 4,
		/// <summary>
		/// AB+ BloodType
		/// </summary>
		AB_Positive = 5,
		/// <summary>
		/// AB- BloodType
		/// </summary>
		AB_Negative = 6,
		/// <summary>
		/// O+ BloodType
		/// </summary>
		O_Positive = 7,
		/// <summary>
		/// O- Blood Type
		/// </summary>
		O_Negative = 8
	}

	public enum Gender
	{
		/// <summary>
		/// gemder - male
		/// </summary>
		male = 1,

		/// <summary>
		/// gender- female
		/// </summary>
		female = 2
	}
}

