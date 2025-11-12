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
    /// Unit tests for the ManagementController.
    /// </summary>
    public class ManagementControllerTests
    {
        private readonly IServiceManager _serviceManager;
        private readonly ILogger<ManagementController> _logger;
        private readonly ManagementController _controller;

        public ManagementControllerTests()
        {
            _serviceManager = Substitute.For<IServiceManager>();
            _logger = Substitute.For<ILogger<ManagementController>>();
            _controller = new ManagementController(_serviceManager, _logger);
        }

        [Fact]
        public void StartService_ReturnsOkResult_WhenStartSucceeds()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "TestService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(true);
            _serviceManager.GetServiceStartupType(request.ServiceName).Returns(ServiceStartType.Automatic);
            _serviceManager.StartService(request.ServiceName).Returns(true);

            // Act
            var result = _controller.StartService(request);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeTrue();
            response.Message.ShouldBe("Service started successfully.");
        }

        [Fact]
        public void StartService_ReturnsBadRequest_WhenServiceIsDisabled()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "TestService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(true);
            _serviceManager.GetServiceStartupType(request.ServiceName).Returns(ServiceStartType.Disabled);

            // Act
            var result = _controller.StartService(request);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = result as BadRequestObjectResult;
            var response = badRequestResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldBe("Cannot start a disabled service.");
        }

        [Fact]
        public void StartService_ReturnsNotFound_WhenServiceDoesNotExist()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "NonExistentService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(false);

            // Act
            var result = _controller.StartService(request);

            // Assert
            result.ShouldBeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public void StopService_ReturnsOkResult_WhenStopSucceeds()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "TestService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(true);
            _serviceManager.StopService(request.ServiceName).Returns(true);

            // Act
            var result = _controller.StopService(request);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeTrue();
            response.Message.ShouldBe("Service stopped successfully.");
        }

        [Fact]
        public void StopService_ReturnsNotFound_WhenServiceDoesNotExist()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "NonExistentService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(false);

            // Act
            var result = _controller.StopService(request);

            // Assert
            result.ShouldBeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public void RestartService_ReturnsOkResult_WhenRestartSucceeds()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "TestService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(true);
            _serviceManager.RestartService(request.ServiceName).Returns(true);

            // Act
            var result = _controller.RestartService(request);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeTrue();
            response.Message.ShouldBe("Service restarted successfully.");
        }

        [Fact]
        public void RestartService_ReturnsNotFound_WhenServiceDoesNotExist()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "NonExistentService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(false);

            // Act
            var result = _controller.RestartService(request);

            // Assert
            result.ShouldBeOfType<NotFoundObjectResult>();
            var notFoundResult = result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldBe("Service not found.");
        }

        [Fact]
        public async Task UninstallService_ReturnsOkResult_WhenUninstallSucceeds()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "TestService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(true);
            _serviceManager.UninstallService(request.ServiceName).Returns(Task.FromResult(true));

            // Act
            var result = await _controller.UninstallService(request);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeTrue();
            response.Message.ShouldBe("Service uninstalled successfully.");
        }

        [Fact]
        public async Task UninstallService_ReturnsNotFound_WhenServiceDoesNotExist()
        {
            // Arrange
            var request = new ServiceOperationRequest { ServiceName = "NonExistentService" };
            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(false);

            // Act
            var result = await _controller.UninstallService(request);

            // Assert
            result.ShouldBeOfType<NotFoundObjectResult>();
        }
    }
}
