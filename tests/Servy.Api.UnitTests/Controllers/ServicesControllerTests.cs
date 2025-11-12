using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Servy.Api.Controllers;
using Servy.Api.Models;
using Servy.Core.DTOs;
using Servy.Core.Enums;
using Servy.Core.Services;
using Servy.Infrastructure.Data;
using Shouldly;
using System.ServiceProcess;
using Xunit;

namespace Servy.Api.UnitTests.Controllers
{
    /// <summary>
    /// Unit tests for the ServicesController.
    /// </summary>
    public class ServicesControllerTests
    {
        private readonly IServiceManager _serviceManager;
        private readonly IServiceRepository _serviceRepository;
        private readonly ILogger<ServicesController> _logger;
        private readonly ServicesController _controller;

        public ServicesControllerTests()
        {
            _serviceManager = Substitute.For<IServiceManager>();
            _serviceRepository = Substitute.For<IServiceRepository>();
            _logger = Substitute.For<ILogger<ServicesController>>();
            _controller = new ServicesController(_serviceManager, _serviceRepository, _logger);
        }

        [Fact]
        public void GetAllServices_ReturnsOkResult_WithServices()
        {
            // Arrange
            var services = new List<ServiceInfo>
            {
                new ServiceInfo
                {
                    Name = "TestService1",
                    Status = ServiceStatus.Running,
                    StartupType = ServiceStartType.Automatic,
                    Description = "Test Service 1",
                    User = "LocalSystem"
                },
                new ServiceInfo
                {
                    Name = "TestService2",
                    Status = ServiceStatus.Stopped,
                    StartupType = ServiceStartType.Manual,
                    Description = "Test Service 2",
                    User = "NT AUTHORITY\\NetworkService"
                }
            };
            _serviceManager.GetAllServices().Returns(services);

            // Act
            var result = _controller.GetAllServices();

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var responseData = okResult!.Value as IEnumerable<ServiceStatusResponse>;
            responseData.ShouldNotBeNull();
            responseData.Count().ShouldBe(2);
            responseData.First().ServiceName.ShouldBe("TestService1");
        }

        [Fact]
        public void GetServiceStatus_ReturnsOkResult_WhenServiceExists()
        {
            // Arrange
            var serviceName = "TestService";
            _serviceManager.IsServiceInstalled(serviceName).Returns(true);
            _serviceManager.GetServiceStatus(serviceName).Returns(ServiceControllerStatus.Running);
            _serviceManager.GetServiceStartupType(serviceName).Returns(ServiceStartType.Automatic);
            _serviceManager.GetServiceDescription(serviceName).Returns("Test Description");
            _serviceManager.GetServiceUser(serviceName).Returns("LocalSystem");

            // Act
            var result = _controller.GetServiceStatus(serviceName);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value as ServiceStatusResponse;
            response.ShouldNotBeNull();
            response.ServiceName.ShouldBe(serviceName);
            response.Status.ShouldBe("Running");
            response.StartupType.ShouldBe("Automatic");
        }

        [Fact]
        public void GetServiceStatus_ReturnsNotFound_WhenServiceDoesNotExist()
        {
            // Arrange
            var serviceName = "NonExistentService";
            _serviceManager.IsServiceInstalled(serviceName).Returns(false);

            // Act
            var result = _controller.GetServiceStatus(serviceName);

            // Assert
            result.ShouldBeOfType<NotFoundObjectResult>();
            var notFoundResult = result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldBe("Service not found.");
        }

        [Fact]
        public void GetServiceStatus_ReturnsBadRequest_WhenServiceNameIsEmpty()
        {
            // Act
            var result = _controller.GetServiceStatus(string.Empty);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = result as BadRequestObjectResult;
            var response = badRequestResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldBe("Service name is required.");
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
            response.Message.ShouldBe("Service installed successfully.");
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
            var notFoundResult = result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldBe("Service not found.");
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
        public async Task ExportService_ReturnsOkResult_WhenExportSucceeds()
        {
            // Arrange
            var request = new ExportServiceRequest
            {
                ServiceName = "TestService",
                FilePath = "C:\\temp\\test-export.json",
                FileType = "json"
            };

            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(true);
            _serviceRepository.GetServiceAsync(request.ServiceName).Returns(Task.FromResult(new ServiceData
            {
                ServiceName = "TestService",
                Description = "Test Description"
            }));

            // Act
            var result = await _controller.ExportService(request);

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var response = okResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeTrue();
            response.Message.ShouldContain("exported");
        }

        [Fact]
        public async Task ExportService_ReturnsNotFound_WhenServiceDoesNotExist()
        {
            // Arrange
            var request = new ExportServiceRequest
            {
                ServiceName = "NonExistentService",
                FilePath = "C:\\temp\\test-export.json"
            };

            _serviceManager.IsServiceInstalled(request.ServiceName).Returns(false);

            // Act
            var result = await _controller.ExportService(request);

            // Assert
            result.ShouldBeOfType<NotFoundObjectResult>();
            var notFoundResult = result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldBe("Service not found.");
        }
    }
}
