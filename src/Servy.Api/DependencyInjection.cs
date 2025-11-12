using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Servy.Core.Config;
using Servy.Core.Helpers;
using Servy.Core.Security;
using Servy.Core.Services;
using Servy.Infrastructure.Data;
using Servy.Infrastructure.Helpers;

namespace Servy.Api
{
    /// <summary>
    /// Configures dependency injection for Servy API services.
    /// </summary>
    public class DependencyInjection
    {
        public static void ConfigureServices(IServiceCollection services, IConfiguration configRoot)
        {
            // Get configuration values
            var connectionString = configRoot.GetConnectionString("DefaultConnection") ?? AppConfig.DefaultConnectionString;
            var aesKeyFilePath = configRoot["Security:AESKeyFilePath"] ?? AppConfig.DefaultAESKeyPath;
            var aesIVFilePath = configRoot["Security:AESIVFilePath"] ?? AppConfig.DefaultAESIVPath;

            // Ensure folders exist
            AppFoldersHelper.EnsureFolders(connectionString, aesKeyFilePath, aesIVFilePath);

            // Register database context
            services.AddSingleton<AppDbContext>(provider => new AppDbContext(connectionString));

            // Initialize database
            var dbContext = new AppDbContext(connectionString);
            DatabaseInitializer.InitializeDatabase(dbContext, SQLiteDbInitializer.Initialize);

            // Register data access
            services.AddScoped<DapperExecutor>(provider =>
            {
                var db = provider.GetRequiredService<AppDbContext>();
                return new DapperExecutor(db);
            });

            // Register security services
            services.AddSingleton<ProtectedKeyProvider>(provider =>
                new ProtectedKeyProvider(aesKeyFilePath, aesIVFilePath));

            services.AddScoped<SecurePassword>(provider =>
            {
                var keyProvider = provider.GetRequiredService<ProtectedKeyProvider>();
                return new SecurePassword(keyProvider);
            });

            // Register serialization
            services.AddScoped<XmlServiceSerializer>();

            // Register repositories
            services.AddScoped<IServiceRepository>(provider =>
            {
                var executor = provider.GetRequiredService<DapperExecutor>();
                var securePassword = provider.GetRequiredService<SecurePassword>();
                var serializer = provider.GetRequiredService<XmlServiceSerializer>();
                return new ServiceRepository(executor, securePassword, serializer);
            });

            // Register service manager
            services.AddScoped<IServiceManager>(provider =>
            {
                var repository = provider.GetRequiredService<IServiceRepository>();
                return new ServiceManager(
                    name => new ServiceControllerWrapper(name),
                    new WindowsServiceApi(),
                    new Win32ErrorProvider(),
                    repository,
                    new WmiSearcher()
                );
            });
        }
    }
}
