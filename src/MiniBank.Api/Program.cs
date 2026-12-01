// MiniBank API giriş noktası: servislerin kaydı (dependency injection) ve HTTP hattı.

using Microsoft.EntityFrameworkCore;
using MiniBank.Api.Errors;
using MiniBank.Application;
using MiniBank.Infrastructure;
using MiniBank.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Bağlantı adresi appsettings.Development.json'dan (lokal) veya ortam değişkeninden gelir:
// ConnectionStrings__MiniBank=Host=...;Password=...
var connectionString = builder.Configuration.GetConnectionString("MiniBank")
    ?? throw new InvalidOperationException("ConnectionStrings:MiniBank tanımlı değil.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

// Hatalar -> standart ProblemDetails JSON (bkz. Errors/ExceptionHandler.cs)
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandler>();

builder.Services.AddControllers();
builder.Services.AddOpenApi(); // /openapi/v1.json dokümanını üretir

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Lokal geliştirmede tabloları otomatik oluştur/güncelle (bekleyen migration'ları uygula)
    using (var scope = app.Services.CreateScope())
    {
        scope.ServiceProvider.GetRequiredService<MiniBankDbContext>().Database.Migrate();
    }

    app.MapOpenApi();
    // Swagger arayüzü: http://localhost:5080/swagger
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "MiniBank API v1"));
}

app.MapControllers();

app.Run();

// Entegrasyon testlerinin (WebApplicationFactory) bu sınıfa erişebilmesi için
public partial class Program;
