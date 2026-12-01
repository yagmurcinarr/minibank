using Microsoft.Extensions.DependencyInjection;
using MiniBank.Application.Services;

namespace MiniBank.Application;

public static class DependencyInjection
{
    /// <summary>Uygulama servislerini kaydeder (istek başına bir örnek: Scoped).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAccountNumberGenerator, AccountNumberGenerator>();
        services.AddScoped<CustomerService>();
        services.AddScoped<AccountService>();
        services.AddScoped<TransferService>();
        return services;
    }
}
