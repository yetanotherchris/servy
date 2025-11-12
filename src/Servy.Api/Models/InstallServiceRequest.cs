using System.ComponentModel.DataAnnotations;

namespace Servy.Api.Models
{
    /// <summary>
    /// Request model for installing a new Windows service.
    /// </summary>
    public class InstallServiceRequest
    {
        /// <summary>
        /// Unique service name to install.
        /// </summary>
        [Required]
        public string ServiceName { get; set; } = string.Empty;

        /// <summary>
        /// Description of the service.
        /// </summary>
        public string? ServiceDescription { get; set; }

        /// <summary>
        /// Path to the executable process.
        /// </summary>
        [Required]
        public string ProcessPath { get; set; } = string.Empty;

        /// <summary>
        /// Startup directory for the process.
        /// </summary>
        public string? StartupDirectory { get; set; }

        /// <summary>
        /// Additional parameters for the process.
        /// </summary>
        public string? ProcessParameters { get; set; }

        /// <summary>
        /// Service startup type (Automatic, AutomaticDelayedStart, Manual, Disabled).
        /// </summary>
        public string? ServiceStartType { get; set; }

        /// <summary>
        /// Process priority level (Idle, BelowNormal, Normal, AboveNormal, High, RealTime).
        /// </summary>
        public string? ProcessPriority { get; set; }

        /// <summary>
        /// Path to stdout log file.
        /// </summary>
        public string? StdoutPath { get; set; }

        /// <summary>
        /// Path to stderr log file.
        /// </summary>
        public string? StderrPath { get; set; }

        /// <summary>
        /// Enable log rotation.
        /// </summary>
        public bool EnableRotation { get; set; }

        /// <summary>
        /// Log rotation size in Megabytes (MB).
        /// </summary>
        public string? RotationSize { get; set; }

        /// <summary>
        /// Enable health monitoring.
        /// </summary>
        public bool EnableHealthMonitoring { get; set; }

        /// <summary>
        /// Heartbeat interval in seconds.
        /// </summary>
        public string? HeartbeatInterval { get; set; }

        /// <summary>
        /// Maximum allowed failed health checks.
        /// </summary>
        public string? MaxFailedChecks { get; set; }

        /// <summary>
        /// Recovery action on failure (None, RestartService, RestartProcess, RestartComputer).
        /// </summary>
        public string? RecoveryAction { get; set; }

        /// <summary>
        /// Maximum restart attempts on failure.
        /// </summary>
        public string? MaxRestartAttempts { get; set; }

        /// <summary>
        /// The failure program path.
        /// </summary>
        public string? FailureProgramPath { get; set; }

        /// <summary>
        /// Failure program startup directory.
        /// </summary>
        public string? FailureProgramStartupDir { get; set; }

        /// <summary>
        /// Additional parameters for the failure program.
        /// </summary>
        public string? FailureProgramParameters { get; set; }

        /// <summary>
        /// Environment variables for the process.
        /// </summary>
        public string? EnvironmentVariables { get; set; }

        /// <summary>
        /// Windows service dependencies (semicolon-separated).
        /// </summary>
        public string? ServiceDependencies { get; set; }

        /// <summary>
        /// The service account username.
        /// </summary>
        public string? User { get; set; }

        /// <summary>
        /// The service account password.
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// The pre-launch executable path.
        /// </summary>
        public string? PreLaunchPath { get; set; }

        /// <summary>
        /// Pre-launch startup directory.
        /// </summary>
        public string? PreLaunchStartupDir { get; set; }

        /// <summary>
        /// Additional parameters for the pre-launch executable.
        /// </summary>
        public string? PreLaunchParameters { get; set; }

        /// <summary>
        /// Environment variables for the pre-launch executable.
        /// </summary>
        public string? PreLaunchEnvironmentVariables { get; set; }

        /// <summary>
        /// Path to stdout log file of the pre-launch executable.
        /// </summary>
        public string? PreLaunchStdoutPath { get; set; }

        /// <summary>
        /// Path to stderr log file of the pre-launch executable.
        /// </summary>
        public string? PreLaunchStderrPath { get; set; }

        /// <summary>
        /// Timeout for the pre-launch executable.
        /// </summary>
        public string? PreLaunchTimeout { get; set; }

        /// <summary>
        /// Number of retry attempts for the pre-launch executable.
        /// </summary>
        public string? PreLaunchRetryAttempts { get; set; }

        /// <summary>
        /// Ignore failure and start service even if pre-launch executable fails.
        /// </summary>
        public bool PreLaunchIgnoreFailure { get; set; }

        /// <summary>
        /// The post-launch executable path.
        /// </summary>
        public string? PostLaunchPath { get; set; }

        /// <summary>
        /// Post-launch startup directory.
        /// </summary>
        public string? PostLaunchStartupDir { get; set; }

        /// <summary>
        /// Additional parameters for the post-launch executable.
        /// </summary>
        public string? PostLaunchParameters { get; set; }

        /// <summary>
        /// Whether debug logs are enabled.
        /// </summary>
        public bool EnableDebugLogs { get; set; }
    }
}
