using System.Security.Claims;
using Common.Authorization;
using Microsoft.AspNetCore.Http;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PatientMicroservice.Commands;
using PatientMicroservice.Controllers;


namespace PatientMicroserviceTests.Controller
{
    public class PatientControllerTests
    {
        private readonly Mock<IMediator> _mediatorMock;
        private readonly PatientController _controller;

        public PatientControllerTests()
        {
            _mediatorMock = new Mock<IMediator>();
            _controller = new PatientController(_mediatorMock.Object, new Mock<ICareRelationships>().Object, NullLogger<PatientController>.Instance);
        }

        // The controller now checks who is calling, so each test signs in as the user the action is meant for.
        private static void SignIn(ControllerBase controller, string role, string? claimType = null, Guid? recordId = null)
        {
            var claims = new List<Claim> { new(AppClaims.Role, role) };
            if (claimType is not null && recordId is Guid id)
            {
                claims.Add(new Claim(claimType, id.ToString()));
            }
            var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test", AppClaims.UserName, AppClaims.Role));
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } };
        }

        [Fact]
        public async Task RegisterPatientAsync_ReturnsOkResult_WhenCommandIsValid()
        {
            // Arrange
            var command = new UpsertPatientCommand
            {
                Name = "TestPatient",
                DateOfBirth = DateOnly.MinValue,
                Gender = "male",
                ContactNumber = "7856932545",
                Email = "test@test.com",
                Address = "Mohali",
                EmergencyContact = "7896325415",
                MedicalHistory = "",
                Allergies = "",
                BloodType = "A_Positive"
            };
          
          var PatientID = Guid.NewGuid();

            _mediatorMock.Setup(m => m.Send(command, default)).ReturnsAsync(PatientID);
            SignIn(_controller, AppRoles.Patient);

            // Act
            var result = await _controller.RegisterPatientAsync(command);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(PatientID, okResult.Value);
        }

        [Fact]
        public async Task UpdatePatientRegistrationAsync_ReturnsOkResult_WhenUpdateIsSuccessful()
        {
            // Arrange
            var patientId = Guid.NewGuid();
            var command = new UpsertPatientCommand
            {
                Name = "TestPatient",
                DateOfBirth = DateOnly.MinValue,
                Gender = "male",
                ContactNumber = "7856932545",
                Email = "test@test.com",
                Address = "Mohali",
                EmergencyContact = "7896325415",
                MedicalHistory = "",
                Allergies = "",
                BloodType = "A_Positive"
            };
          var PatientID = Guid.NewGuid();

            _mediatorMock.Setup(m => m.Send(It.IsAny<UpsertPatientCommand>(), default)).ReturnsAsync(PatientID);
            SignIn(_controller, AppRoles.Patient, AppClaims.PatientId, patientId);

            // Act
            var result = await _controller.UpdatePatientRegistrationAsync(patientId, command);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(PatientID, okResult.Value);
            _mediatorMock.Verify(m => m.Send(It.Is<UpsertPatientCommand>(c => c.PatientID == patientId), default), Times.Once);
        }

        [Fact]
        public async Task UpdatePatientRegistrationAsync_ReturnsConflict_WhenTheRecordChangedMeanwhile()
        {
            var patientId = Guid.NewGuid();
            _mediatorMock.Setup(m => m.Send(It.IsAny<UpsertPatientCommand>(), default)).ThrowsAsync(new DbUpdateConcurrencyException());
            SignIn(_controller, AppRoles.Patient, AppClaims.PatientId, patientId);

            var result = await _controller.UpdatePatientRegistrationAsync(patientId, new UpsertPatientCommand());

            var conflict = Assert.IsType<ConflictObjectResult>(result);
            Assert.Contains("Reload and try again", Assert.IsType<string>(conflict.Value));
        }
    }
}