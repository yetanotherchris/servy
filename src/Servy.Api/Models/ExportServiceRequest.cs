using System.ComponentModel.DataAnnotations;

namespace Servy.Api.Models
{
    /// <summary>
    /// Request model for exporting a service configuration.
    /// </summary>
    public class ExportServiceRequest
    {
        /// <summary>
        /// The service name to export.
        /// </summary>
        [Required]
        public string ServiceName { get; set; } = string.Empty;

        /// <summary>
        /// The file path where the configuration will be exported.
        /// </summary>
        [Required]
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// The configuration file type (json or xml).
        /// </summary>
        public string? FileType { get; set; }
    }
}
