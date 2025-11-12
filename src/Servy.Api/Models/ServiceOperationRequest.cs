using System.ComponentModel.DataAnnotations;

namespace Servy.Api.Models
{
    /// <summary>
    /// Request model for service operations (start, stop, restart, uninstall).
    /// </summary>
    public class ServiceOperationRequest
    {
        /// <summary>
        /// The service name.
        /// </summary>
        [Required]
        public string ServiceName { get; set; } = string.Empty;
    }
}
