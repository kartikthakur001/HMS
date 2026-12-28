using AppointmentMicroservice.Entities;
using AppointmentMicroservice.Repository;
using AuthenticationMicroservice.Repository;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Repository;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

namespace Hms.Hosting
{
	/// <summary>
	/// Anonymizes a purged account's patient or doctor record and the names stored on its appointments.
	/// Record and appointment ids stay the same, so history still links up, but no longer identifies the person.
	/// A record that is already gone is skipped. A purged doctor's future appointments are marked not booked.
	/// </summary>
	public class LinkedRecordAnonymizer : ILinkedRecordAnonymizer
	{
		private readonly IPatientRepository _patients;
		private readonly IDoctorRepository _doctors;
		private readonly IAppointmentRepository _appointments;

		public LinkedRecordAnonymizer(IPatientRepository patients, IDoctorRepository doctors, IAppointmentRepository appointments)
		{
			_patients = patients;
			_doctors = doctors;
			_appointments = appointments;
		}

		public async Task AnonymizePatientAsync(Guid patientId, CancellationToken cancellationToken)
		{
			var patient = await _patients.GetByPatientIdAsync(patientId, cancellationToken);
			if (patient is not null)
			{
				patient.Anonymize();
				await _patients.UpdateEntitiesAsync(patient, cancellationToken);
			}

			// The repository has no query by patient, so this scans all appointments; fine for a daily job.
			foreach (var appointment in await _appointments.GetAllAppointmentsAsync(cancellationToken) ?? new List<Appointment>())
			{
				if (appointment.PatientID == patientId)
				{
					appointment.AnonymizePatient(Patient.AnonymizedName);
					await _appointments.UpdateEntitiesAsync(appointment, cancellationToken);
				}
			}
		}

		public async Task AnonymizeDoctorAsync(Guid doctorId, CancellationToken cancellationToken)
		{
			var doctor = await _doctors.GetByDoctorIdAsync(doctorId, cancellationToken);
			if (doctor is not null)
			{
				doctor.Anonymize();
				await _doctors.UpdateEntitiesAsync(doctor, cancellationToken);
			}

			var now = DateTime.UtcNow;
			foreach (var appointment in await _appointments.GetAllAppointmentsAsync(cancellationToken) ?? new List<Appointment>())
			{
				if (appointment.DoctorID == doctorId)
				{
					appointment.AnonymizeDoctor(Doctor.AnonymizedName);

					// The doctor is gone, so appointments still ahead can't happen. They stay on record, marked not booked.
					if (appointment.AppointmentDateTime > now)
					{
						appointment.MarkNotBooked();
					}

					await _appointments.UpdateEntitiesAsync(appointment, cancellationToken);
				}
			}
		}
	}
}
