using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Servy.Api.Controllers;
using Servy.Api.Models;
using Servy.Core.Enums;
using Servy.Core.Services;
using Shouldly;
using Xunit;

namespace Servy.Api.UnitTests.Controllers
{
    /// <summary>
    /// Unit tests for the InstallationController.
    /// </summary>
    public class InstallationControllerTests
    {
        private readonly IServiceManager _serviceManager;
        private readonly ILogger<InstallationController> _logger;
        private readonly InstallationController _controller;

        public InstallationControllerTests()
        {
            _serviceManager = Substitute.For<IServiceManager>();
            _logger = Substitute.For<ILogger<InstallationController>>();
            _controller = new InstallationController(_serviceManager, _logger);
        }

        [Fact]
        public async Task InstallService_ReturnsOkResult_WhenInstallationSucceeds()
        {
            // Arrange
            var request = new InstallServiceRequest
            {
                ServiceName = "TestService",
                ServiceDescription = "Test Service Description",
                ProcessPath = "C:\\Windows\\System32\\notepad.exe",
                StartupDirectory = "C:\\Windows\\System32",
                ServiceStartType = "Automatic",
                ProcessPriority = "Normal"
            };

            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(false);
            _serviceManager.InstallService(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<ServiceStartType>(),
                Arg.Any<ProcessPriority>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<ulong>(),
                Arg.Any<bool>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<RecoveryAction>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<bool>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<bool>()
            ).Returns(Task.FromResult(true));

            // Act
            var result = await _controller.InstallService(request);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeTrue();
            response.Message.ShouldBe("Service configuration saved successfully.");
        }

        [Fact]
        public async Task InstallService_ReturnsConflict_WhenServiceAlreadyExists()
        {
            // Arrange
            var request = new InstallServiceRequest
            {
                ServiceName = "ExistingService",
                ProcessPath = "C:\\Windows\\System32\\notepad.exe"
            };

            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(true);

            // Act
            var result = await _controller.InstallService(request);

            // Assert
            result.ShouldBeOfType<ConflictObjectResult>();
            var conflictResult = result as ConflictObjectResult;
            var response = conflictResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldContain("already exists");
        }

        [Fact]
        public async Task UpdateService_ReturnsOkResult_WhenUpdateSucceeds()
        {
            // Arrange
            var request = new InstallServiceRequest
            {
                ServiceName = "TestService",
                ServiceDescription = "Updated Description",
                ProcessPath = "C:\\Windows\\System32\\notepad.exe",
                ServiceStartType = "Manual"
            };

            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(true);
            _serviceManager.InstallService(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<ServiceStartType>(),
                Arg.Any<ProcessPriority>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<ulong>(),
                Arg.Any<bool>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<RecoveryAction>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<int>(),
                Arg.Any<bool>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<bool>()
            ).Returns(Task.FromResult(true));

            // Act
            var result = await _controller.UpdateService(request);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeTrue();
        }

        [Fact]
        public async Task UpdateService_ReturnsNotFound_WhenServiceDoesNotExist()
        {
            // Arrange
            var request = new InstallServiceRequest
            {
                ServiceName = "NonExistentService",
                ProcessPath = "C:\\Windows\\System32\\notepad.exe"
            };

            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(false);

            // Act
            var result = await _controller.UpdateService(request);

            // Assert
            result.ShouldBeOfType<NotFoundObjectResult>();
            var notFoundResult = result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldContain("not found");
        }
    }
}
