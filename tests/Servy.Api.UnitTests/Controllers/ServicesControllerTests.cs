using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Servy.Api.Controllers;
using Servy.Api.Models;
using Servy.Core.DTOs;
using Servy.Core.Enums;
using Servy.Core.Services;
using Shouldly;
using System.ServiceProcess;
using Xunit;

namespace Servy.Api.UnitTests.Controllers
{
    /// <summary>
    /// Unit tests for the ServicesController (query and search operations).
    /// </summary>
    public class ServicesControllerTests
    {
        private readonly IServiceManager _serviceManager;
        private readonly ILogger<ServicesController> _logger;
        private readonly ServicesController _controller;

        public ServicesControllerTests()
        {
            _serviceManager = Substitute.For<IServiceManager>();
            _logger = Substitute.For<ILogger<ServicesController>>();
            _controller = new ServicesController(_serviceManager, _logger);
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
        public void SearchServices_ReturnsFilteredByName()
        {
            // Arrange
            var services = new List<ServiceInfo>
            {
                new ServiceInfo { Name = "TestService1", Status = ServiceStatus.Running, StartupType = ServiceStartType.Automatic },
                new ServiceInfo { Name = "TestService2", Status = ServiceStatus.Stopped, StartupType = ServiceStartType.Manual },
                new ServiceInfo { Name = "OtherService", Status = ServiceStatus.Running, StartupType = ServiceStartType.Automatic }
            };
            _serviceManager.GetAllServices().Returns(services);

            // Act
            var result = _controller.SearchServices(nameFilter: "Test");

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var responseData = okResult!.Value as IEnumerable<ServiceStatusResponse>;
            responseData.ShouldNotBeNull();
            responseData.Count().ShouldBe(2);
            responseData.All(s => s.ServiceName.Contains("Test")).ShouldBeTrue();
        }

        [Fact]
        public void SearchServices_ReturnsFilteredByStatus()
        {
            // Arrange
            var services = new List<ServiceInfo>
            {
                new ServiceInfo { Name = "Service1", Status = ServiceStatus.Running, StartupType = ServiceStartType.Automatic },
                new ServiceInfo { Name = "Service2", Status = ServiceStatus.Stopped, StartupType = ServiceStartType.Manual },
                new ServiceInfo { Name = "Service3", Status = ServiceStatus.Running, StartupType = ServiceStartType.Automatic }
            };
            _serviceManager.GetAllServices().Returns(services);

            // Act
            var result = _controller.SearchServices(statusFilter: "Running");

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var responseData = okResult!.Value as IEnumerable<ServiceStatusResponse>;
            responseData.ShouldNotBeNull();
            responseData.Count().ShouldBe(2);
            responseData.All(s => s.Status == "Running").ShouldBeTrue();
        }

        [Fact]
        public void SearchServices_ReturnsFilteredByStartupType()
        {
            // Arrange
            var services = new List<ServiceInfo>
            {
                new ServiceInfo { Name = "Service1", Status = ServiceStatus.Running, StartupType = ServiceStartType.Automatic },
                new ServiceInfo { Name = "Service2", Status = ServiceStatus.Stopped, StartupType = ServiceStartType.Manual },
                new ServiceInfo { Name = "Service3", Status = ServiceStatus.Running, StartupType = ServiceStartType.Automatic }
            };
            _serviceManager.GetAllServices().Returns(services);

            // Act
            var result = _controller.SearchServices(startupTypeFilter: "Automatic");

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var responseData = okResult!.Value as IEnumerable<ServiceStatusResponse>;
            responseData.ShouldNotBeNull();
            responseData.Count().ShouldBe(2);
            responseData.All(s => s.StartupType == "Automatic").ShouldBeTrue();
        }

        [Fact]
        public void SearchServices_ReturnsAllServices_WhenNoFilterProvided()
        {
            // Arrange
            var services = new List<ServiceInfo>
            {
                new ServiceInfo { Name = "Service1", Status = ServiceStatus.Running, StartupType = ServiceStartType.Automatic },
                new ServiceInfo { Name = "Service2", Status = ServiceStatus.Stopped, StartupType = ServiceStartType.Manual }
            };
            _serviceManager.GetAllServices().Returns(services);

            // Act
            var result = _controller.SearchServices();

            // Assert
            result.ShouldBeOfType<OkObjectResult>();
            var okResult = result as OkObjectResult;
            var responseData = okResult!.Value as IEnumerable<ServiceStatusResponse>;
            responseData.ShouldNotBeNull();
            responseData.Count().ShouldBe(2);
        }
    }
}
