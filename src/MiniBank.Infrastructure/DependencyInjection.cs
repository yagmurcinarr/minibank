using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniBank.Application.Abstractions;
using MiniBank.Application.Idempotency;
using MiniBank.Infrastructure.Persistence;
using MiniBank.Infrastructure.Persistence.Repositories;

namespace MiniBank.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Infrastructure katmanının servislerini (veritabanı vb.) DI konteynerine kaydeder.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<MiniBankDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
