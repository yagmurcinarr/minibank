using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace MiniBank.Tests.Integration;

/// <summary>
/// Entegrasyon testleri için gerçek uygulama + gerçek PostgreSQL.
/// Testcontainers, testler başlarken Docker'da geçici bir PostgreSQL açar, bitince siler.
/// WebApplicationFactory, API'yi bellekte (gerçek port açmadan) çalıştırır.
/// </summary>
public sealed class MiniBankApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public Task InitializeAsync() => _db.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development: açılışta migration'lar otomatik uygulanır (bkz. Program.cs)
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:MiniBank", _db.GetConnectionString());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _db.DisposeAsync();
        await base.DisposeAsync();
    }
}

/// <summary>Tüm entegrasyon test sınıfları aynı konteyneri paylaşır (her sınıf için yeniden açılmaz).</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<MiniBankApiFactory>
{
    public const string Name = "api";
}
