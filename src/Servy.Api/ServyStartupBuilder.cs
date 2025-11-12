using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Servy.Api
{
    /// <summary>
    /// Configures the Servy API application services and middleware pipeline.
    /// </summary>
    public class ServyStartupBuilder
    {
        public static WebApplication Configure(WebApplicationBuilder builder)
        {
            ConfigureSerilog(builder);
            ConfigureServices(builder.Services, builder.Configuration);

            var webApp = builder.Build();
            ConfigureWebApplication(webApp, webApp.Environment);

            return webApp;
        }

        private static void ConfigureSerilog(WebApplicationBuilder builder)
        {
            builder.Host.UseSerilog((context, loggerConfig) =>
            {
                loggerConfig
                    .Enrich.FromLogContext()
                    .WriteTo.Console(
                        Serilog.Events.LogEventLevel.Information,
                        "[{Timestamp:yyyy-MM-dd HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}{Exception}"
                    )
                    .MinimumLevel.Information();

                loggerConfig.Enrich.FromLogContext();
            });
        }

        private static void ConfigureServices(IServiceCollection services, ConfigurationManager configRoot)
        {
            services.AddLogging();
            services.AddHttpLogging(_ => { });
            services.AddRouting();
            services.AddControllers();

            // Add CORS
            services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                });
            });

            // Add API documentation
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
                {
                    Title = "Servy API",
                    Version = "v1",
                    Description = "A RESTful API for Windows Service Management - mirrors the functionality of the Servy CLI tool"
                });

                // Enable XML documentation comments
                var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                {
                    c.IncludeXmlComments(xmlPath);
                }
            });

            // Register Servy dependencies
            DependencyInjection.ConfigureServices(services, configRoot);
        }

        private static void ConfigureWebApplication(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseHttpLogging();
            }

            // Always enable Swagger for API documentation
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "Servy API v1");
                c.RoutePrefix = string.Empty; // Serve Swagger UI at the app's root
            });

            app.UseCors("AllowAll");

            app.UseRouting();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}
