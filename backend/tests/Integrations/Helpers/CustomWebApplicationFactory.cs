using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyUAAcademiaB.Data;

namespace integrations.Helpers
{
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("hostBuilder:reloadConfigOnChange", "false");
            builder.UseSetting("FRONTEND_URL", "http://localhost:5173");
            builder.UseSetting("Key", "test-secret-key-for-testing-only-not-used-in-prod");

            builder.ConfigureServices(services =>
            {
                var toRemove = services.Where(d =>
                    d.ServiceType == typeof(DataContext) ||
                    (d.ServiceType.IsGenericType && d.ServiceType.GenericTypeArguments.Contains(typeof(DataContext))))
                    .ToList();

                foreach (var d in toRemove) services.Remove(d);

                services.AddDbContext<DataContext>(o =>
                    o.UseNpgsql("Host=localhost;Database=never_used_in_tests;Username=x;Password=x")
                     .UseSnakeCaseNamingConvention());

                services.AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, options => { });
            });
        }
    }
}
