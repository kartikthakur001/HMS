using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using MediatR;
using PatientMicroservice.Controllers;
using PatientMicroservice.Commands;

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
        var command = new UpsertPatientCommand { };
        var expectedResponse = new { /* Expected response properties */ };

            _mediatorMock.Setup(m => m.Send(command, default));

        // Act
        var result = await _controller.RegisterPatientAsync(command);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(expectedResponse, okResult.Value);
    }

    [Fact]
    public async Task RegisterPatientAsync_ReturnsBadRequest_WhenCommandIsNull()
    {
        // Arrange
        UpsertPatientCommand command = null;

        // Act
        var result = await _controller.RegisterPatientAsync(command);

        // Assert
        Assert.IsType<BadRequestResult>(result);
    }
}
}



