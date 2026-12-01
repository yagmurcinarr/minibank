// MiniBank API giriş noktası: servislerin kaydı (dependency injection) ve HTTP hattı.

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(); // /openapi/v1.json dokümanını üretir

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // Swagger arayüzü: http://localhost:5080/swagger
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "MiniBank API v1"));
}

app.MapControllers();

app.Run();

// Entegrasyon testlerinin (WebApplicationFactory) bu sınıfa erişebilmesi için
public partial class Program;
