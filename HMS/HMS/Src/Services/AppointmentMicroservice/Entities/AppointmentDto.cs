namespace AppointmentMicroservice.Entities
{
    public class AppointmentDto
    {
        // Unique identifier for the appointment
        public Guid AppointmentID { get; init; }

        // Unique identifier for the patient
        public Guid PatientID { get; init; }

        // Name of the patient
        public string PatientName { get; init; } = string.Empty;

        // Unique identifier for the doctor
        public Guid DoctorID { get; init; }

        // Name of the doctor
        public string DoctorName { get; init; } = string.Empty;

        // Reason for the visit
        public string ReasonforVisit { get; init; } = string.Empty;

        // Date and time of the appointment
        public DateTime AppointmentDateTime { get; init; }

        // Status of the appointment (e.g., Scheduled, Completed, Cancelled)
        public string Status { get; init; } = string.Empty;

        // Visit length. Null on appointments saved before visits had one
        public int? DurationMinutes { get; init; }

        // Price in rupees when booked. Null if the doctor had none set
        public decimal? Fee { get; init; }

        // Set when Status is Cancelled: "Patient" or "Doctor"
        public string? CancelledBy { get; init; }

        // Set when Status is Cancelled (UTC)
        public DateTime? CancelledAtUtc { get; init; }

        // Optional note from whoever cancelled
        public string? CancellationNote { get; init; }
    }
}
