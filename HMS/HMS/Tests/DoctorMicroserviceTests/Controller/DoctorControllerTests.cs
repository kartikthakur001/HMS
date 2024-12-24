using DoctorMicroservice.Commands;
using DoctorMicroservice.Controllers;
using DoctorMicroservice.Entities;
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
            _controller = new DoctorController(_mediatorMock.Object);
        }
         [Fact]
        public async Task RegisterPatientAsync_ReturnsOkResult_WhenCommandIsValid()
        {
            // Arrange
            var command = new UpsertDoctorCommand
            {
                Name = "TestDoctor",
                Specialization = Common.Enums.Specialization.Neurology,
                LicenseNumber = "123456",
                ContactInfo = "7856932545",
                HospitalAffiliation = "Test Hospital"
            };
            var expectedResponse = new DoctorDto
            {
                DoctorID = Guid.NewGuid(),
                Name = "TestDoctor",
                Specialization = "Neurology",
                LicenseNumber = "123456",
                ContactInfo = "7856932545",
                HospitalAffiliation = "Test Hospital"
            };

            _mediatorMock.Setup(m => m.Send(It.IsAny<UpsertDoctorCommand>(), default)).ReturnsAsync(expectedResponse);
            // Act
            var result = await _controller.CreateDoctorRecordAsync(command);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(expectedResponse, okResult.Value);
        }

        [Fact]
        public async Task UpdatePatientRegistrationAsync_ReturnsOkResult_WhenUpdateIsSuccessful()
        {
            // Arrange
            var doctorId = Guid.NewGuid();
            var command = new UpsertDoctorCommand
            {
                Name = "TestDoctor",
                Specialization = Common.Enums.Specialization.Neurology,
                LicenseNumber = "123456",
                ContactInfo = "7856932545",
                HospitalAffiliation = "Test Hospital"
            };
            var expectedResponse = new DoctorDto
            {
                DoctorID = Guid.NewGuid(),
                Name = "TestDoctor",
                Specialization = "Neurology",
                LicenseNumber = "123456",
                ContactInfo = "7856932545",
                HospitalAffiliation = "Test Hospital"
            };

            _mediatorMock.Setup(m => m.Send(It.IsAny<UpsertDoctorCommand>(), default)).ReturnsAsync(expectedResponse);

            // Act
            var result = await _controller.UpdateDoctorAsync(doctorId, command);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(expectedResponse, okResult.Value);
            _mediatorMock.Verify(m => m.Send(It.Is<UpsertDoctorCommand>(c => c.DoctorID == doctorId), default), Times.Once);
        }
    }
}