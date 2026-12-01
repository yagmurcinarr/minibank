using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniBank.Infrastructure.Persistence;

namespace MiniBank.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Infrastructure katmanının servislerini (veritabanı vb.) DI konteynerine kaydeder.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<MiniBankDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }
}
