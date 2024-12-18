namespace PatientMicroservice.Entities
{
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