using AutoMapper;
using Common.Enums;
using DoctorClient;
using DoctorClient.DTOs;
using Moq;
using PatientMicroservice.Commands;
using PatientMicroservice.Entities;
using PatientMicroservice.Repository;

namespace PatientMicroserviceTests.Commands
{
	public class AddPrescriptionTests
	{
		private readonly Mock<IPatientRepository> _patients = new();
		private readonly Mock<IDoctorServiceClient> _doctors = new();
		private readonly Mock<IMapper> _mapper = new();

		public AddPrescriptionTests()
		{
			_doctors
				.Setup(d => d.GetDoctorByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((Guid id, CancellationToken _) => new DoctorDto { DoctorID = id });
			_mapper
				.Setup(m => m.Map<PrescriptionDto>(It.IsAny<object>()))
				.Returns((object source) => new PrescriptionDto { DoctorId = ((Prescription)source).DoctorId });
		}

		[Fact]
		public async Task A_second_doctors_prescription_is_stored_and_returned_under_the_second_doctor()
		{
			var patient = NewPatient();
			var firstDoctor = Guid.NewGuid();
			var secondDoctor = Guid.NewGuid();
			_patients.Setup(p => p.GetByPatientIdAsync(patient.PatientId, It.IsAny<CancellationToken>())).ReturnsAsync(patient);
			var handler = new AddPrescriptionCommandHandler(_patients.Object, _doctors.Object, _mapper.Object);

			await handler.Handle(Prescribe(patient, firstDoctor, "Ibuprofen"), CancellationToken.None);
			var returned = await handler.Handle(Prescribe(patient, secondDoctor, "Paracetamol"), CancellationToken.None);

			Assert.Equal(secondDoctor, patient.Prescription!.DoctorId);
			Assert.Equal("Paracetamol", Assert.Single(patient.Prescription.MedicineDetails!).Medicine);
			Assert.Equal(secondDoctor, returned.DoctorId);
		}

		private static AddPrescriptionCommand Prescribe(Patient patient, Guid doctorId, string medicine) => new()
		{
			PatientID = patient.PatientId,
			DoctorId = doctorId,
			MedicineDetails = [new MedicineDetail(medicine, DosageInstruction.OD)],
			DateIssued = new DateOnly(2026, 12, 29),
		};

		private static Patient NewPatient() => new(new PatientDetails
		{
			Name = "Test Patient",
			DateOfBirth = new DateOnly(1990, 4, 12),
			Gender = Gender.female,
			ContactNumber = "5550100",
			Email = "patient@example.com",
			Address = "12 Hill Road",
			EmergencyContact = "5550101",
			MedicalHistory = "",
			Allergies = "",
			BloodType = BloodType.B_Positive,
		})
		{
			PatientId = Guid.NewGuid(),
		};
	}
}
