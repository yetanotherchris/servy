using Microsoft.AspNetCore.Mvc;
using Servy.Api.Models;
using Servy.Core.Enums;
using Servy.Core.Services;

namespace Servy.Api.Controllers
{
    /// <summary>
    /// API controller for managing Windows service lifecycle operations.
    /// Handles starting, stopping, restarting, and uninstalling services.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ManagementController : ControllerBase
    {
        private readonly IServiceManager _serviceManager;
        private readonly ILogger<ManagementController> _logger;

        public ManagementController(
            IServiceManager serviceManager,
            ILogger<ManagementController> logger)
        {
            _serviceManager = serviceManager;
            _logger = logger;
        }

        /// <summary>
        /// Start a Windows service.
        /// </summary>
        /// <param name="request">Service start request.</param>
        /// <returns>Result of the start operation.</returns>
        [HttpPost("start")]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ServiceResponse), StatusCodes.Status400BadRequest)]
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
    }
}
