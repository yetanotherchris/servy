using System.ComponentModel.DataAnnotations;

namespace Servy.Api.Models
{
    /// <summary>
    /// Request model for importing a service configuration.
    /// </summary>
    public class ImportServiceRequest
    {
        /// <summary>
        /// The file path from which to import the configuration.
        /// </summary>
        [Required]
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// Optional new service name (overrides the name in the file).
        /// </summary>
        public string? ServiceName { get; set; }
    }
}
