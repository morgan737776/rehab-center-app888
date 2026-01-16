using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Tests.Integration;

/// <summary>
/// WebApplicationFactory для Integration тестов
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Удаляем реальный DbContext
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<RehabCenterDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Добавляем InMemory database для тестов
            services.AddDbContext<RehabCenterDbContext>(options =>
            {
                options.UseInMemoryDatabase("TestDb");
            });
        });

        builder.UseEnvironment("Testing");
    }
}


