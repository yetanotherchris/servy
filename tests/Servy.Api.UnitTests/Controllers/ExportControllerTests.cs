using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Servy.Api.Controllers;
using Servy.Api.Models;
using Servy.Core.DTOs;
using Servy.Core.Services;
using Servy.Infrastructure.Data;
using Shouldly;
using Xunit;

namespace Servy.Api.UnitTests.Controllers
{
    /// <summary>
    /// Unit tests for the ExportController.
    /// </summary>
    public class ExportControllerTests
    {
        private readonly IServiceManager _serviceManager;
        private readonly IServiceRepository _serviceRepository;
        private readonly ILogger<ExportController> _logger;
        private readonly ExportController _controller;

        public ExportControllerTests()
        {
            _serviceManager = Substitute.For<IServiceManager>();
            _serviceRepository = Substitute.For<IServiceRepository>();
            _logger = Substitute.For<ILogger<ExportController>>();
            _controller = new ExportController(_serviceManager, _serviceRepository, _logger);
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

        [Fact]
        public async Task ExportService_ReturnsBadRequest_WhenServiceNameOrFilePathIsEmpty()
        {
            // Arrange
            var request = new ExportServiceRequest
            {
                ServiceName = "",
                FilePath = ""
            };

            // Act
            var result = await _controller.ExportService(request);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task ImportService_ReturnsConflict_WhenServiceAlreadyExists()
        {
            // Arrange
            var tempFile = Path.GetTempFileName();
            var serviceConfig = new ServiceData
            {
                ServiceName = "ExistingService",
                Description = "Test"
            };
            await File.WriteAllTextAsync(tempFile, System.Text.Json.JsonSerializer.Serialize(serviceConfig));

            var request = new ImportServiceRequest
            {
                FilePath = tempFile
            };

            _serviceManager.IsServiceInstalled(serviceConfig.ServiceName).Returns(true);

            // Act
            var result = await _controller.ImportService(request);

            // Assert
            result.ShouldBeOfType<ConflictObjectResult>();
            var conflictResult = result as ConflictObjectResult;
            var response = conflictResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldContain("already exists");

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task ImportService_ReturnsBadRequest_WhenFileDoesNotExist()
        {
            // Arrange
            var request = new ImportServiceRequest
            {
                FilePath = "C:\\nonexistent\\file.json"
            };

            // Act
            var result = await _controller.ImportService(request);

            // Assert
            result.ShouldBeOfType<BadRequestObjectResult>();
            var badRequestResult = result as BadRequestObjectResult;
            var response = badRequestResult!.Value as ServiceResponse;
            response.ShouldNotBeNull();
            response.Success.ShouldBeFalse();
            response.Message.ShouldBe("File not found.");
        }
    }
}
