using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Servy.Api;

namespace Servy.Api.UnitTests.Integration
{
    /// <summary>
    /// Custom WebApplicationFactory for integration testing.
    /// </summary>
    public class ApiWebApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                // Override services for testing if needed
                // Example: Replace real services with test doubles
            });

            builder.UseEnvironment("Testing");
        }
    }
}
