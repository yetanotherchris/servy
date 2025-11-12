using Microsoft.AspNetCore.Mvc;
using Servy.Api.Models;
using Servy.Core.Services;
using Servy.Infrastructure.Data;

namespace Servy.Api.Controllers
{
    /// <summary>
    /// API controller for exporting and importing Windows service configurations.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ExportController : ControllerBase
    {
        private readonly IServiceManager _serviceManager;
        private readonly IServiceRepository _serviceRepository;
        private readonly ILogger<ExportController> _logger;

        public ExportController(
            IServiceManager serviceManager,
            IServiceRepository serviceRepository,
            ILogger<ExportController> logger)
        {
            _serviceManager = serviceManager;
            _serviceRepository = serviceRepository;
            _logger = logger;
        }

        /// <summary>
        /// Export a service configuration to a JSON file.
        /// </summary>
        /// <param name="request">Export service request.</param>
        /// <returns>Result of the export operation.</returns>
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ExportService([FromBody] ExportServiceRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.ServiceName) || string.IsNullOrWhiteSpace(request.FilePath))
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service name and file path are required."
                    });
                }

                var exists = _serviceManager.IsServiceInstalled(request.ServiceName);
                if (!exists)
                {
                    return NotFound(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service not found."
                    });
                }

                var serviceConfig = await _serviceRepository.GetServiceAsync(request.ServiceName);
                if (serviceConfig == null)
                {
                    return NotFound(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service configuration not found in repository."
                    });
                }

                // Export logic
                var fileType = request.FileType?.ToLower() ?? "json";
                if (fileType == "json")
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(serviceConfig,
                        new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    await System.IO.File.WriteAllTextAsync(request.FilePath, json);
                }
                else
                {
                    // XML export would use the existing XmlServiceSerializer
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Only JSON export is currently supported via API."
                    });
                }

                return Ok(new ServiceResponse
                {
                    Success = true,
                    Message = $"Service configuration exported to {request.FilePath}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting service {ServiceName}", request.ServiceName);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error exporting service: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Import a service configuration from a file.
        /// </summary>
        /// <param name="request">Import service request.</param>
        /// <returns>Result of the import operation.</returns>
        [HttpPost("import")]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ImportService([FromBody] ImportServiceRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.FilePath))
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "File path is required."
                    });
                }

                if (!System.IO.File.Exists(request.FilePath))
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "File not found."
                    });
                }

                // Read and parse the JSON file
                var json = await System.IO.File.ReadAllTextAsync(request.FilePath);
                var serviceConfig = System.Text.Json.JsonSerializer.Deserialize<Core.DTOs.ServiceData>(json);

                if (serviceConfig == null)
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Invalid service configuration file."
                    });
                }

                // Override service name if provided
                if (!string.IsNullOrWhiteSpace(request.ServiceName))
                {
                    serviceConfig.ServiceName = request.ServiceName;
                }

                // Check if service already exists
                var exists = _serviceManager.IsServiceInstalled(serviceConfig.ServiceName);
                if (exists)
                {
                    return Conflict(new ServiceResponse
                    {
                        Success = false,
                        Message = $"Service '{serviceConfig.ServiceName}' already exists. Delete it first or use a different name."
                    });
                }

                // Install the service using the imported configuration
                var success = await _serviceManager.InstallService(
                    serviceName: serviceConfig.ServiceName,
                    description: serviceConfig.Description,
                    wrapperExePath: serviceConfig.WrapperExePath,
                    realExePath: serviceConfig.RealExePath,
                    workingDirectory: serviceConfig.WorkingDirectory,
                    realArgs: serviceConfig.RealArgs,
                    startType: serviceConfig.StartType,
                    processPriority: serviceConfig.ProcessPriority,
                    stdoutPath: serviceConfig.StdoutPath,
                    stderrPath: serviceConfig.StderrPath,
                    enableRotation: serviceConfig.EnableRotation,
                    rotationSizeInBytes: serviceConfig.RotationSizeInBytes,
                    enableHealthMonitoring: serviceConfig.EnableHealthMonitoring,
                    heartbeatInterval: serviceConfig.HeartbeatInterval,
                    maxFailedChecks: serviceConfig.MaxFailedChecks,
                    recoveryAction: serviceConfig.RecoveryAction,
                    maxRestartAttempts: serviceConfig.MaxRestartAttempts,
                    environmentVariables: serviceConfig.EnvironmentVariables,
                    serviceDependencies: serviceConfig.ServiceDependencies,
                    username: serviceConfig.Username,
                    password: serviceConfig.Password,
                    preLaunchExePath: serviceConfig.PreLaunchExePath,
                    preLaunchWorkingDirectory: serviceConfig.PreLaunchWorkingDirectory,
                    preLaunchArgs: serviceConfig.PreLaunchArgs,
                    preLaunchEnvironmentVariables: serviceConfig.PreLaunchEnvironmentVariables,
                    preLaunchStdoutPath: serviceConfig.PreLaunchStdoutPath,
                    preLaunchStderrPath: serviceConfig.PreLaunchStderrPath,
                    preLaunchTimeout: serviceConfig.PreLaunchTimeout,
                    preLaunchRetryAttempts: serviceConfig.PreLaunchRetryAttempts,
                    preLaunchIgnoreFailure: serviceConfig.PreLaunchIgnoreFailure,
                    failureProgramPath: serviceConfig.FailureProgramPath,
                    failureProgramWorkingDirectory: serviceConfig.FailureProgramWorkingDirectory,
                    failureProgramArgs: serviceConfig.FailureProgramArgs,
                    postLaunchExePath: serviceConfig.PostLaunchExePath,
                    postLaunchWorkingDirectory: serviceConfig.PostLaunchWorkingDirectory,
                    postLaunchArgs: serviceConfig.PostLaunchArgs,
                    enableDebugLogs: serviceConfig.EnableDebugLogs
                );

                if (success)
                {
                    return Ok(new ServiceResponse
                    {
                        Success = true,
                        Message = $"Service '{serviceConfig.ServiceName}' imported successfully."
                    });
                }
                else
                {
                    return StatusCode(500, new ServiceResponse
                    {
                        Success = false,
                        Message = "Failed to import service."
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importing service from {FilePath}", request.FilePath);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error importing service: {ex.Message}"
                });
            }
        }
    }
}
