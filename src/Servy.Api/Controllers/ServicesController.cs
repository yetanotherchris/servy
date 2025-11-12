using Microsoft.AspNetCore.Mvc;
using Servy.Api.Models;
using Servy.CLI.Validators;
using Servy.Core.Config;
using Servy.Core.DTOs;
using Servy.Core.Enums;
using Servy.Core.Services;
using Servy.Infrastructure.Data;
using System.ServiceProcess;

namespace Servy.Api.Controllers
{
    /// <summary>
    /// API controller for managing Windows services.
    /// Provides RESTful endpoints for service installation, configuration, and lifecycle management.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ServicesController : ControllerBase
    {
        private readonly IServiceManager _serviceManager;
        private readonly IServiceRepository _serviceRepository;
        private readonly IServiceInstallValidator _validator;
        private readonly ILogger<ServicesController> _logger;

        public ServicesController(
            IServiceManager serviceManager,
            IServiceRepository serviceRepository,
            ILogger<ServicesController> logger)
        {
            _serviceManager = serviceManager;
            _serviceRepository = serviceRepository;
            _validator = new ServiceInstallValidator();
            _logger = logger;
        }

        /// <summary>
        /// Get all installed Windows services.
        /// </summary>
        /// <returns>List of all services with their status information.</returns>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ServiceStatusResponse>), StatusCodes.Status200OK)]
        public IActionResult GetAll Services()
        {
            try
            {
                var services = _serviceManager.GetAllServices();
                var response = services.Select(s => new ServiceStatusResponse
                {
                    ServiceName = s.Name,
                    Status = s.Status.ToString(),
                    StartupType = s.StartupType?.ToString(),
                    Description = s.Description,
                    User = s.User
                });

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all services");
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error retrieving services: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Get the status of a specific Windows service.
        /// </summary>
        /// <param name="serviceName">The name of the service.</param>
        /// <returns>Service status information.</returns>
        [HttpGet("{serviceName}/status")]
        [ProducesResponseType(typeof(ServiceStatusResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status404NotFound)]
        public IActionResult GetServiceStatus(string serviceName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(serviceName))
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service name is required."
                    });
                }

                var exists = _serviceManager.IsServiceInstalled(serviceName);
                if (!exists)
                {
                    return NotFound(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service not found."
                    });
                }

                var status = _serviceManager.GetServiceStatus(serviceName);
                var startupType = _serviceManager.GetServiceStartupType(serviceName);
                var description = _serviceManager.GetServiceDescription(serviceName);
                var user = _serviceManager.GetServiceUser(serviceName);

                return Ok(new ServiceStatusResponse
                {
                    ServiceName = serviceName,
                    Status = status.ToString(),
                    StartupType = startupType?.ToString(),
                    Description = description,
                    User = user
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting service status for {ServiceName}", serviceName);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error getting service status: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Install a new Windows service.
        /// </summary>
        /// <param name="request">Service installation configuration.</param>
        /// <returns>Result of the installation operation.</returns>
        [HttpPost("install")]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> InstallService([FromBody] InstallServiceRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Invalid request data."
                    });
                }

                // Map request to options for validation
                var opts = MapToInstallOptions(request);
                var validation = _validator.Validate(opts);
                if (!validation.Success)
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = validation.Message
                    });
                }

                // Parse enums and values
                var startType = ParseEnum<ServiceStartType>(request.ServiceStartType, ServiceStartType.Automatic);
                var priority = ParseEnum<ProcessPriority>(request.ProcessPriority, ProcessPriority.Normal);
                var recoveryAction = ParseEnum<RecoveryAction>(request.RecoveryAction, RecoveryAction.None);

                var rotationSize = ParseUInt64(request.RotationSize, AppConfig.DefaultRotationSize) * 1024 * 1024;
                var heartbeat = ParseInt32(request.HeartbeatInterval, AppConfig.DefaultHeartbeatInterval);
                var maxFailed = ParseInt32(request.MaxFailedChecks, AppConfig.DefaultMaxFailedChecks);
                var maxRestart = ParseInt32(request.MaxRestartAttempts, AppConfig.DefaultMaxRestartAttempts);
                var preLaunchTimeout = ParseInt32(request.PreLaunchTimeout, AppConfig.DefaultPreLaunchTimeoutSeconds);
                var preLaunchRetry = ParseInt32(request.PreLaunchRetryAttempts, AppConfig.DefaultPreLaunchRetryAttempts);

                // Install service
                var success = await _serviceManager.InstallService(
                    serviceName: request.ServiceName,
                    description: request.ServiceDescription ?? string.Empty,
                    wrapperExePath: AppConfig.ServyServiceCLIExe,
                    realExePath: request.ProcessPath,
                    workingDirectory: request.StartupDirectory,
                    realArgs: request.ProcessParameters,
                    startType: startType,
                    processPriority: priority,
                    stdoutPath: request.StdoutPath,
                    stderrPath: request.StderrPath,
                    enableRotation: request.EnableRotation,
                    rotationSizeInBytes: rotationSize,
                    enableHealthMonitoring: request.EnableHealthMonitoring,
                    heartbeatInterval: heartbeat,
                    maxFailedChecks: maxFailed,
                    recoveryAction: recoveryAction,
                    maxRestartAttempts: maxRestart,
                    environmentVariables: request.EnvironmentVariables,
                    serviceDependencies: request.ServiceDependencies,
                    username: request.User,
                    password: request.Password,
                    preLaunchExePath: request.PreLaunchPath,
                    preLaunchWorkingDirectory: request.PreLaunchStartupDir,
                    preLaunchArgs: request.PreLaunchParameters,
                    preLaunchEnvironmentVariables: request.PreLaunchEnvironmentVariables,
                    preLaunchStdoutPath: request.PreLaunchStdoutPath,
                    preLaunchStderrPath: request.PreLaunchStderrPath,
                    preLaunchTimeout: preLaunchTimeout,
                    preLaunchRetryAttempts: preLaunchRetry,
                    preLaunchIgnoreFailure: request.PreLaunchIgnoreFailure,
                    failureProgramPath: request.FailureProgramPath,
                    failureProgramWorkingDirectory: request.FailureProgramStartupDir,
                    failureProgramArgs: request.FailureProgramParameters,
                    postLaunchExePath: request.PostLaunchPath,
                    postLaunchWorkingDirectory: request.PostLaunchStartupDir,
                    postLaunchArgs: request.PostLaunchParameters,
                    enableDebugLogs: request.EnableDebugLogs
                );

                if (success)
                {
                    return Ok(new ServiceResponse
                    {
                        Success = true,
                        Message = "Service installed successfully."
                    });
                }
                else
                {
                    return StatusCode(500, new ServiceResponse
                    {
                        Success = false,
                        Message = "Failed to install service."
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error installing service {ServiceName}", request.ServiceName);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error installing service: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Uninstall a Windows service.
        /// </summary>
        /// <param name="request">Service uninstall request.</param>
        /// <returns>Result of the uninstall operation.</returns>
        [HttpPost("uninstall")]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UninstallService([FromBody] ServiceOperationRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.ServiceName))
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service name is required."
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

                var success = await _serviceManager.UninstallService(request.ServiceName);
                if (success)
                {
                    return Ok(new ServiceResponse
                    {
                        Success = true,
                        Message = "Service uninstalled successfully."
                    });
                }
                else
                {
                    return StatusCode(500, new ServiceResponse
                    {
                        Success = false,
                        Message = "Failed to uninstall service."
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uninstalling service {ServiceName}", request.ServiceName);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error uninstalling service: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Start a Windows service.
        /// </summary>
        /// <param name="request">Service start request.</param>
        /// <returns>Result of the start operation.</returns>
        [HttpPost("start")]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status404NotFound)]
        public IActionResult StartService([FromBody] ServiceOperationRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.ServiceName))
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service name is required."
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

                var startupType = _serviceManager.GetServiceStartupType(request.ServiceName);
                if (startupType == ServiceStartType.Disabled)
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Cannot start a disabled service."
                    });
                }

                var success = _serviceManager.StartService(request.ServiceName);
                if (success)
                {
                    return Ok(new ServiceResponse
                    {
                        Success = true,
                        Message = "Service started successfully."
                    });
                }
                else
                {
                    return StatusCode(500, new ServiceResponse
                    {
                        Success = false,
                        Message = "Failed to start service."
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting service {ServiceName}", request.ServiceName);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error starting service: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Stop a Windows service.
        /// </summary>
        /// <param name="request">Service stop request.</param>
        /// <returns>Result of the stop operation.</returns>
        [HttpPost("stop")]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status404NotFound)]
        public IActionResult StopService([FromBody] ServiceOperationRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.ServiceName))
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service name is required."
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

                var success = _serviceManager.StopService(request.ServiceName);
                if (success)
                {
                    return Ok(new ServiceResponse
                    {
                        Success = true,
                        Message = "Service stopped successfully."
                    });
                }
                else
                {
                    return StatusCode(500, new ServiceResponse
                    {
                        Success = false,
                        Message = "Failed to stop service."
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping service {ServiceName}", request.ServiceName);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error stopping service: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Restart a Windows service.
        /// </summary>
        /// <param name="request">Service restart request.</param>
        /// <returns>Result of the restart operation.</returns>
        [HttpPost("restart")]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status404NotFound)]
        public IActionResult RestartService([FromBody] ServiceOperationRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.ServiceName))
                {
                    return BadRequest(new ServiceResponse
                    {
                        Success = false,
                        Message = "Service name is required."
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

                var success = _serviceManager.RestartService(request.ServiceName);
                if (success)
                {
                    return Ok(new ServiceResponse
                    {
                        Success = true,
                        Message = "Service restarted successfully."
                    });
                }
                else
                {
                    return StatusCode(500, new ServiceResponse
                    {
                        Success = false,
                        Message = "Failed to restart service."
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restarting service {ServiceName}", request.ServiceName);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error restarting service: {ex.Message}"
                });
            }
        }

        /// <summary>
        /// Export service configuration to a file.
        /// </summary>
        /// <param name="request">Export service request.</param>
        /// <returns>Result of the export operation.</returns>
        [HttpPost("export")]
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

                // Export logic (would need to implement file writing)
                var fileType = request.FileType?.ToLower() ?? "json";
                if (fileType == "json")
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(serviceConfig, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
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

        #region Helper Methods

        private CLI.Options.InstallServiceOptions MapToInstallOptions(InstallServiceRequest request)
        {
            return new CLI.Options.InstallServiceOptions
            {
                ServiceName = request.ServiceName,
                ServiceDescription = request.ServiceDescription,
                ProcessPath = request.ProcessPath,
                StartupDirectory = request.StartupDirectory,
                ProcessParameters = request.ProcessParameters,
                ServiceStartType = request.ServiceStartType,
                ProcessPriority = request.ProcessPriority,
                StdoutPath = request.StdoutPath,
                StderrPath = request.StderrPath,
                EnableRotation = request.EnableRotation,
                RotationSize = request.RotationSize,
                EnableHealthMonitoring = request.EnableHealthMonitoring,
                HeartbeatInterval = request.HeartbeatInterval,
                MaxFailedChecks = request.MaxFailedChecks,
                RecoveryAction = request.RecoveryAction,
                MaxRestartAttempts = request.MaxRestartAttempts,
                FailureProgramPath = request.FailureProgramPath,
                FailureProgramStartupDir = request.FailureProgramStartupDir,
                FailureProgramParameters = request.FailureProgramParameters,
                EnvironmentVariables = request.EnvironmentVariables,
                ServiceDependencies = request.ServiceDependencies,
                User = request.User,
                Password = request.Password,
                PreLaunchPath = request.PreLaunchPath,
                PreLaunchStartupDir = request.PreLaunchStartupDir,
                PreLaunchParameters = request.PreLaunchParameters,
                PreLaunchEnvironmentVariables = request.PreLaunchEnvironmentVariables,
                PreLaunchStdoutPath = request.PreLaunchStdoutPath,
                PreLaunchStderrPath = request.PreLaunchStderrPath,
                PreLaunchTimeout = request.PreLaunchTimeout,
                PreLaunchRetryAttempts = request.PreLaunchRetryAttempts,
                PreLaunchIgnoreFailure = request.PreLaunchIgnoreFailure,
                PostLaunchPath = request.PostLaunchPath,
                PostLaunchStartupDir = request.PostLaunchStartupDir,
                PostLaunchParameters = request.PostLaunchParameters,
                EnableDebugLogs = request.EnableDebugLogs
            };
        }

        private static T ParseEnum<T>(string? value, T defaultValue) where T : struct, Enum
        {
            if (string.IsNullOrWhiteSpace(value))
                return defaultValue;

            return Enum.TryParse<T>(value, true, out var result) ? result : defaultValue;
        }

        private static int ParseInt32(string? value, int defaultValue)
        {
            if (string.IsNullOrWhiteSpace(value))
                return defaultValue;

            return int.TryParse(value, out var result) ? result : defaultValue;
        }

        private static ulong ParseUInt64(string? value, ulong defaultValue)
        {
            if (string.IsNullOrWhiteSpace(value))
                return defaultValue;

            return ulong.TryParse(value, out var result) ? result : defaultValue;
        }

        #endregion
    }
}
