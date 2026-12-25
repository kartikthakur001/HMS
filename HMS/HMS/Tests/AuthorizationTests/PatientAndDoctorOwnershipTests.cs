using DoctorMicroservice.Commands;
using DoctorMicroservice.Controllers;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PatientMicroservice.Commands;
using PatientMicroservice.Controllers;

namespace AuthorizationTests
{
	public class PatientAndDoctorOwnershipTests
	{
		private readonly Mock<IMediator> _mediator = new();

		[Fact]
		public async Task Patient_CanViewAndEditOnlyTheirOwnRecord()
		{
			var own = Guid.NewGuid();
			var other = Guid.NewGuid();
			var patients = new PatientController(_mediator.Object).As(TestPrincipals.Patient(own));

			Assert.IsNotType<ForbidResult>((await patients.GetPatientDataByIdAsync(own)).Result);
			Assert.IsType<ForbidResult>((await patients.GetPatientDataByIdAsync(other)).Result);
			Assert.IsType<OkObjectResult>(await patients.UpdatePatientRegistrationAsync(own, new UpsertPatientCommand()));
			Assert.IsType<ForbidResult>(await patients.UpdatePatientRegistrationAsync(other, new UpsertPatientCommand()));
		}

		[Fact]
		public async Task Patient_CanCreateARecordOnlyBeforeBeingLinked()
		{
			Assert.IsType<OkObjectResult>(await new PatientController(_mediator.Object).As(TestPrincipals.Patient(null)).RegisterPatientAsync(new UpsertPatientCommand()));
			Assert.IsType<ForbidResult>(await new PatientController(_mediator.Object).As(TestPrincipals.Patient(Guid.NewGuid())).RegisterPatientAsync(new UpsertPatientCommand()));
		}

		[Fact]
		public async Task AdminAndDoctor_CanViewAnyPatient()
		{
			var id = Guid.NewGuid();
			Assert.IsNotType<ForbidResult>((await new PatientController(_mediator.Object).As(TestPrincipals.Admin()).GetPatientDataByIdAsync(id)).Result);
			Assert.IsNotType<ForbidResult>((await new PatientController(_mediator.Object).As(TestPrincipals.Doctor(Guid.NewGuid())).GetPatientDataByIdAsync(id)).Result);
		}

		[Fact]
		public async Task Doctor_PrescribesOnlyInTheirOwnName()
		{
			var own = Guid.NewGuid();
			var patients = new PatientController(_mediator.Object).As(TestPrincipals.Doctor(own));

			var mine = new AddPrescriptionCommand { PatientID = Guid.NewGuid(), DoctorId = own };
			var forged = new AddPrescriptionCommand { PatientID = Guid.NewGuid(), DoctorId = Guid.NewGuid() };

			Assert.IsNotType<ForbidResult>(await patients.AddPrescriptionAsync(mine));
			Assert.IsType<ForbidResult>(await patients.AddPrescriptionAsync(forged));
		}

		[Fact]
		public async Task Doctor_ManagesOnlyTheirOwnProfileAndSchedule()
		{
			var own = Guid.NewGuid();
			var other = Guid.NewGuid();
			var doctors = new DoctorController(_mediator.Object).As(TestPrincipals.Doctor(own));

			Assert.IsType<OkObjectResult>(await doctors.UpdateDoctorAsync(own, new UpsertDoctorCommand()));
			Assert.IsType<ForbidResult>(await doctors.UpdateDoctorAsync(other, new UpsertDoctorCommand()));
			Assert.IsNotType<ForbidResult>(await doctors.AddSchedulesAsync(new UpsertScheduleCommand { DoctorId = own }));
			Assert.IsType<ForbidResult>(await doctors.AddSchedulesAsync(new UpsertScheduleCommand { DoctorId = other }));
			Assert.IsType<ForbidResult>(await doctors.DeleteScheduleAsync(Guid.NewGuid(), other));
		}
	}
}
