using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PatientMicroservice.Commands;
using PatientMicroservice.Controllers;
using PatientMicroservice.Entities;
using Xunit;

namespace PatientMicroserviceTests.Controller
{
    public class PatientControllerTests
    {
         private readonly Mock<IMediator> _mediatorMock;
        private readonly PatientController _controller;

        public PatientControllerTests()
        {
            _mediatorMock = new Mock<IMediator>();
            _controller = new PatientController(_mediatorMock.Object);
        }

        [Fact]
        public async Task RegisterPatientAsync_ReturnsOkResult_WhenCommandIsValid()
        {
            // Arrange
            var command = new UpsertPatientCommand
            {
                Name = "TestPatient",
                DateOfBirth = DateOnly.MinValue,
                Gender = Gender.male,
                ContactNumber = "7856932545",
                Email = "test@test.com",
                Address = "Mohali",
                EmergencyContact = "7896325415",
                MedicalHistory = "",
                Allergies = "",
                BloodType = PatientMicroservice.Entities.BloodType.A_Positive
            };
            var expectedResponse = new PatientDto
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

            _mediatorMock.Setup(m => m.Send(command, default)).ReturnsAsync(expectedResponse);

            // Act
            var result = await _controller.RegisterPatientAsync(command);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(expectedResponse, okResult.Value);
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
                Gender = Gender.male,
                ContactNumber = "7856932545",
                Email = "test@test.com",
                Address = "Mohali",
                EmergencyContact = "7896325415",
                MedicalHistory = "",
                Allergies = "",
                BloodType = PatientMicroservice.Entities.BloodType.A_Positive
            };
            var expectedResponse = new PatientDto
            {
                PatientId = patientId,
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

            _mediatorMock.Setup(m => m.Send(It.IsAny<UpsertPatientCommand>(), default)).ReturnsAsync(expectedResponse);

            // Act
            var result = await _controller.UpdatePatientRegistrationAsync(patientId, command);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(expectedResponse, okResult.Value);
            _mediatorMock.Verify(m => m.Send(It.Is<UpsertPatientCommand>(c => c.PatientID == patientId), default), Times.Once);
        }
    }
}