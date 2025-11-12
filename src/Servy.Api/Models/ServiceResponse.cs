namespace Servy.Api.Models
{
    /// <summary>
    /// Response model for successful service operations.
    /// </summary>
    public class ServiceResponse
    {
        /// <summary>
        /// Indicates whether the operation was successful.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Message describing the result of the operation.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Optional data payload.
        /// </summary>
        public object? Data { get; set; }
    }
}
