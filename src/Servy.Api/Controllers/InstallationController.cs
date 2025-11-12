using Microsoft.AspNetCore.Mvc;
using Servy.Api.Models;
using Servy.CLI.Validators;
using Servy.Core.Config;
using Servy.Core.Enums;
using Servy.Core.Services;

namespace Servy.Api.Controllers
{
    /// <summary>
    /// API controller for installing and updating Windows services.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class InstallationController : ControllerBase
    {
        private readonly IServiceManager _serviceManager;
        private readonly IServiceInstallValidator _validator;
        private readonly ILogger<InstallationController> _logger;

        public InstallationController(
            IServiceManager serviceManager,
            ILogger<InstallationController> logger)
        {
            _serviceManager = serviceManager;
            _validator = new ServiceInstallValidator();
            _logger = logger;
        }

        /// <summary>
        /// Install a new Windows service.
        /// </summary>
        /// <param name="request">Service installation configuration.</param>
        /// <returns>Result of the installation operation.</returns>
        [HttpPost]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status409Conflict)]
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

                // Check if service already exists
                var exists = _serviceManager.IsServiceInstalled(request.ServiceName);
                if (exists)
                {
                    return Conflict(new ServiceResponse
                    {
                        Success = false,
                        Message = $"Service '{request.ServiceName}' already exists. Use PUT /api/installation to update it."
                    });
                }

                var result = await InstallOrUpdateServiceInternal(request);
                return result;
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
        /// Update an existing Windows service configuration.
        /// </summary>
        /// <param name="request">Service update configuration.</param>
        /// <returns>Result of the update operation.</returns>
        [HttpPut]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateService([FromBody] InstallServiceRequest request)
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

                // Check if service exists
                var exists = _serviceManager.IsServiceInstalled(request.ServiceName);
                if (!exists)
                {
                    return NotFound(new ServiceResponse
                    {
                        Success = false,
                        Message = $"Service '{request.ServiceName}' not found. Use POST /api/installation to create it."
                    });
                }

                var result = await InstallOrUpdateServiceInternal(request);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating service {ServiceName}", request.ServiceName);
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error updating service: {ex.Message}"
                });
            }
        }

        #region Private Methods

        private async Task<IActionResult> InstallOrUpdateServiceInternal(InstallServiceRequest request)
        {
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

            // Install or update service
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
                    Message = "Service configuration saved successfully."
                });
            }
            else
            {
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = "Failed to save service configuration."
                });
            }
        }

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
