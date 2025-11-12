namespace Servy.Api.Models
{
    /// <summary>
    /// Response model for service status queries.
    /// </summary>
    public class ServiceStatusResponse
    {
        /// <summary>
        /// The service name.
        /// </summary>
        public string ServiceName { get; set; } = string.Empty;

        /// <summary>
        /// The current status of the service.
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// The startup type of the service.
        /// </summary>
        public string? StartupType { get; set; }

        /// <summary>
        /// The description of the service.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// The account under which the service runs.
        /// </summary>
        public string? User { get; set; }
    }
}
