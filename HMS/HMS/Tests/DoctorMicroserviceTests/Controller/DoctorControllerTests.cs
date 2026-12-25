using System.Security.Claims;
using Common.Authorization;
using Microsoft.AspNetCore.Http;
using DoctorMicroservice.Commands;
using DoctorMicroservice.Controllers;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DoctorMicroserviceTests.Controller
{
    public class DoctorControllerTests
    {
        private readonly Mock<IMediator> _mediatorMock;
        private readonly DoctorController _controller;

        public DoctorControllerTests()
        {
            _mediatorMock = new Mock<IMediator>();
            _controller = new DoctorController(_mediatorMock.Object, new Mock<IDisabledRecordLookup>().Object);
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
            var command = new UpsertDoctorCommand
            {
                Name = "TestDoctor",
                Specialization = "Neurology",
                LicenseNumber = "123456",
                ContactInfo = "7856932545",
                HospitalAffiliation = "Test Hospital"
            };
           
            var DoctorID = Guid.NewGuid();

            _mediatorMock.Setup(m => m.Send(It.IsAny<UpsertDoctorCommand>(), default)).ReturnsAsync(DoctorID);
            // Act
            var result = await _controller.CreateDoctorRecordAsync(command);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(DoctorID, okResult.Value);
        }

        [Fact]
        public async Task UpdatePatientRegistrationAsync_ReturnsOkResult_WhenUpdateIsSuccessful()
        {
            // Arrange
            var doctorId = Guid.NewGuid();
            var command = new UpsertDoctorCommand
            {
                Name = "TestDoctor",
                Specialization="Neurology",
                LicenseNumber = "123456",
                ContactInfo = "7856932545",
                HospitalAffiliation = "Test Hospital"
            };

           var DoctorID = Guid.NewGuid();


            _mediatorMock.Setup(m => m.Send(It.IsAny<UpsertDoctorCommand>(), default)).ReturnsAsync(DoctorID);
            SignIn(_controller, AppRoles.Doctor, AppClaims.DoctorId, doctorId);

            // Act
            var result = await _controller.UpdateDoctorAsync(doctorId, command);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(DoctorID, okResult.Value);
            _mediatorMock.Verify(m => m.Send(It.Is<UpsertDoctorCommand>(c => c.DoctorID == doctorId), default), Times.Once);
        }
    }
}