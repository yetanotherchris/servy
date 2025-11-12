using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Servy.Api
{
    /// <summary>
    /// Main entry point for the Servy API application.
    /// </summary>
    public partial class Program
    {
        public static void Main(string[] args)
        {
            try
            {
                // Configure
                WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
                var host = ServyStartupBuilder.Configure(builder);

                // Start
                var logger = host.Services.GetService<ILogger<Program>>();
                logger?.LogInformation("Servy API started successfully");

                host.Run();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Host terminated unexpectedly:\n" + ex.ToString());
                Environment.Exit(1);
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
