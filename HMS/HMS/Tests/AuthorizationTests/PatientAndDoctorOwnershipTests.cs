using Common.Authorization;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Entities;
using DoctorMicroservice.Queries;
using DoctorMicroservice.Controllers;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PatientMicroservice.Commands;
using PatientMicroservice.Controllers;
using PatientMicroservice.Entities;
using PatientMicroservice.Queries;

namespace AuthorizationTests
{
	public class PatientAndDoctorOwnershipTests
	{
		private readonly Mock<IMediator> _mediator = new();
		private readonly Mock<ICareRelationships> _care = new();
		private readonly Mock<IDisabledRecordLookup> _disabled = new();

		public PatientAndDoctorOwnershipTests()
		{
			_care.Setup(c => c.GetPatientIdsForDoctorAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<Guid>());
			_disabled.Setup(d => d.GetDisabledDoctorIdsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<Guid>());
		}

		private PatientController Patients() => new(_mediator.Object, _care.Object, NullLogger<PatientController>.Instance);

		private DoctorController Doctors() => new(_mediator.Object, _disabled.Object);

		[Fact]
		public async Task Patient_CanViewAndEditOnlyTheirOwnRecord()
		{
			var own = Guid.NewGuid();
			var other = Guid.NewGuid();
			var patients = Patients().As(TestPrincipals.Patient(own));

			Assert.IsNotType<ForbidResult>((await patients.GetPatientDataByIdAsync(own)).Result);
			Assert.IsType<ForbidResult>((await patients.GetPatientDataByIdAsync(other)).Result);
			Assert.IsType<OkObjectResult>(await patients.UpdatePatientRegistrationAsync(own, new UpsertPatientCommand()));
			Assert.IsType<ForbidResult>(await patients.UpdatePatientRegistrationAsync(other, new UpsertPatientCommand()));
		}

		[Fact]
		public async Task Patient_CanCreateARecordOnlyBeforeBeingLinked()
		{
			Assert.IsType<OkObjectResult>(await Patients().As(TestPrincipals.Patient(null)).RegisterPatientAsync(new UpsertPatientCommand()));
			Assert.IsType<ForbidResult>(await Patients().As(TestPrincipals.Patient(Guid.NewGuid())).RegisterPatientAsync(new UpsertPatientCommand()));
		}

		[Fact]
		public async Task Admin_CanViewAnyPatient()
		{
			Assert.IsNotType<ForbidResult>((await Patients().As(TestPrincipals.Admin()).GetPatientDataByIdAsync(Guid.NewGuid())).Result);
		}

		[Fact]
		public async Task Doctor_SeesOnlyPatientsTheyHaveAppointmentsWith()
		{
			var doctor = Guid.NewGuid();
			var mine = new PatientDto { PatientId = Guid.NewGuid() };
			var notMine = new PatientDto { PatientId = Guid.NewGuid() };
			GivenDoctorsPatients(doctor, mine.PatientId);
			_mediator.Setup(m => m.Send(It.IsAny<GetAllPatientsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<PatientDto> { mine, notMine });

			var asDoctor = Patients().As(TestPrincipals.Doctor(doctor));

			Assert.Equal(mine, Assert.Single(await asDoctor.GetAllPatientsDataAsync()));
			Assert.IsNotType<ForbidResult>((await asDoctor.GetPatientDataByIdAsync(mine.PatientId)).Result);
			Assert.IsType<ForbidResult>((await asDoctor.GetPatientDataByIdAsync(notMine.PatientId)).Result);
			Assert.Equal(2, (await Patients().As(TestPrincipals.Admin()).GetAllPatientsDataAsync()).Count);
		}

		[Fact]
		public async Task Doctor_AddsRecordsOnlyForTheirOwnPatients()
		{
			var doctor = Guid.NewGuid();
			var mine = Guid.NewGuid();
			var notMine = Guid.NewGuid();
			GivenDoctorsPatients(doctor, mine);
			var asDoctor = Patients().As(TestPrincipals.Doctor(doctor));

			Assert.IsNotType<ForbidResult>(await asDoctor.AddMedicalRecordAsync(new AddMedicalRecordCommand { PatientID = mine.ToString() }));
			Assert.IsType<ForbidResult>(await asDoctor.AddMedicalRecordAsync(new AddMedicalRecordCommand { PatientID = notMine.ToString() }));
			Assert.IsType<ForbidResult>(await asDoctor.AddMedicalRecordAsync(new AddMedicalRecordCommand { PatientID = "not-a-guid" }));
		}

		[Fact]
		public async Task Doctor_PrescribesOnlyInTheirOwnName_ForTheirOwnPatients()
		{
			var doctor = Guid.NewGuid();
			var mine = Guid.NewGuid();
			GivenDoctorsPatients(doctor, mine);
			var asDoctor = Patients().As(TestPrincipals.Doctor(doctor));

			Assert.IsNotType<ForbidResult>(await asDoctor.AddPrescriptionAsync(new AddPrescriptionCommand { PatientID = mine, DoctorId = doctor }));
			Assert.IsType<ForbidResult>(await asDoctor.AddPrescriptionAsync(new AddPrescriptionCommand { PatientID = mine, DoctorId = Guid.NewGuid() }));
			Assert.IsType<ForbidResult>(await asDoctor.AddPrescriptionAsync(new AddPrescriptionCommand { PatientID = Guid.NewGuid(), DoctorId = doctor }));
		}

		[Fact]
		public async Task DisabledDoctors_AreHiddenFromEveryoneButAdmin()
		{
			var active = new DoctorDto { DoctorID = Guid.NewGuid() };
			var off = new DoctorDto { DoctorID = Guid.NewGuid() };
			_disabled.Setup(d => d.GetDisabledDoctorIdsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<Guid> { off.DoctorID });
			_mediator.Setup(m => m.Send(It.IsAny<GetAllDoctorsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<DoctorDto> { active, off });
			_mediator.Setup(m => m.Send(It.IsAny<GetDoctorQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(off);

			var asPatient = Doctors().As(TestPrincipals.Patient(Guid.NewGuid()));
			Assert.Equal(active, Assert.Single(await asPatient.GetAllDoctorsAsync()));
			Assert.Null(await asPatient.GetDoctorByIdAsync(off.DoctorID));

			var asAdmin = Doctors().As(TestPrincipals.Admin());
			Assert.Equal(2, (await asAdmin.GetAllDoctorsAsync()).Count);
			Assert.Equal(off, await asAdmin.GetDoctorByIdAsync(off.DoctorID));
		}

		private void GivenDoctorsPatients(Guid doctorId, params Guid[] patientIds)
		{
			var set = patientIds.ToHashSet();
			_care.Setup(c => c.GetPatientIdsForDoctorAsync(doctorId, It.IsAny<CancellationToken>())).ReturnsAsync(set);
			_care.Setup(c => c.IsDoctorsPatientAsync(doctorId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
				.ReturnsAsync((Guid _, Guid patientId, CancellationToken _) => set.Contains(patientId));
		}

		[Fact]
		public async Task Doctor_ManagesOnlyTheirOwnProfileAndSchedule()
		{
			var own = Guid.NewGuid();
			var other = Guid.NewGuid();
			var doctors = Doctors().As(TestPrincipals.Doctor(own));

			Assert.IsType<OkObjectResult>(await doctors.UpdateDoctorAsync(own, new UpsertDoctorCommand()));
			Assert.IsType<ForbidResult>(await doctors.UpdateDoctorAsync(other, new UpsertDoctorCommand()));
			Assert.IsNotType<ForbidResult>(await doctors.AddSchedulesAsync(new UpsertScheduleCommand { DoctorId = own }));
			Assert.IsType<ForbidResult>(await doctors.AddSchedulesAsync(new UpsertScheduleCommand { DoctorId = other }));
			Assert.IsType<ForbidResult>(await doctors.DeleteScheduleAsync(Guid.NewGuid(), other));
		}
	}
}
