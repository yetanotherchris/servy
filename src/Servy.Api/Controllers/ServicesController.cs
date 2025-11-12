using Microsoft.AspNetCore.Mvc;
using Servy.Api.Models;
using Servy.Core.DTOs;
using Servy.Core.Enums;
using Servy.Core.Services;
using System.ServiceProcess;

namespace Servy.Api.Controllers
{
    /// <summary>
    /// API controller for querying and searching Windows services.
    /// Provides endpoints for listing, viewing, and filtering services.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ServicesController : ControllerBase
    {
        private readonly IServiceManager _serviceManager;
        private readonly ILogger<ServicesController> _logger;

        public ServicesController(
            IServiceManager serviceManager,
            ILogger<ServicesController> logger)
        {
            _serviceManager = serviceManager;
            _logger = logger;
        }

        /// <summary>
        /// Get all installed Windows services.
        /// </summary>
        /// <returns>List of all services with their status information.</returns>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<ServiceStatusResponse>), StatusCodes.Status200OK)]
        public IActionResult GetAllServices()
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
        [HttpGet("{serviceName}")]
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
        /// Search and filter services by name, status, or startup type.
        /// </summary>
        /// <param name="nameFilter">Filter by service name (partial match, case-insensitive).</param>
        /// <param name="statusFilter">Filter by service status (Running, Stopped, etc.).</param>
        /// <param name="startupTypeFilter">Filter by startup type (Automatic, Manual, Disabled).</param>
        /// <returns>Filtered list of services.</returns>
        [HttpGet("search")]
        [ProducesResponseType(typeof(IEnumerable<ServiceStatusResponse>), StatusCodes.Status200OK)]
        public IActionResult SearchServices(
            [FromQuery] string? nameFilter = null,
            [FromQuery] string? statusFilter = null,
            [FromQuery] string? startupTypeFilter = null)
        {
            try
            {
                var services = _serviceManager.GetAllServices();
                var query = services.AsEnumerable();

                // Filter by name
                if (!string.IsNullOrWhiteSpace(nameFilter))
                {
                    query = query.Where(s => s.Name.Contains(nameFilter, StringComparison.OrdinalIgnoreCase) ||
                                            (s.Description?.Contains(nameFilter, StringComparison.OrdinalIgnoreCase) ?? false));
                }

                // Filter by status
                if (!string.IsNullOrWhiteSpace(statusFilter) &&
                    Enum.TryParse<ServiceStatus>(statusFilter, true, out var statusEnum))
                {
                    query = query.Where(s => s.Status == statusEnum);
                }

                // Filter by startup type
                if (!string.IsNullOrWhiteSpace(startupTypeFilter) &&
                    Enum.TryParse<ServiceStartType>(startupTypeFilter, true, out var startupTypeEnum))
                {
                    query = query.Where(s => s.StartupType == startupTypeEnum);
                }

                var response = query.Select(s => new ServiceStatusResponse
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
                _logger.LogError(ex, "Error searching services");
                return StatusCode(500, new ServiceResponse
                {
                    Success = false,
                    Message = $"Error searching services: {ex.Message}"
                });
            }
        }
    }
}
