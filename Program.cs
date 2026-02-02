using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configurar CORS para permitir pruebas desde herramientas externas
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Configurar logging
builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddConsole();
    logging.SetMinimumLevel(LogLevel.Information);
});

var app = builder.Build();

// Middleware para reescribir /admin a /admin.html
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/admin")
    {
        context.Request.Path = "/admin.html";
    }
    await next();
});

// Servir archivos estáticos (HTML, CSS, JS)
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Mensaje de bienvenida con instrucciones
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("=".PadLeft(80, '='));
logger.LogInformation("🔐 JWT Security Demo - Vulnerabilidad de Algoritmo 'none'");
logger.LogInformation("=".PadLeft(80, '='));
logger.LogInformation("");
logger.LogInformation("📋 ENDPOINTS DISPONIBLES:");
logger.LogInformation("");
logger.LogInformation("❌ VULNERABLES (Aceptan algoritmo 'none'):");
logger.LogInformation("   POST   /api/vulnerableauth/login");
logger.LogInformation("   GET    /api/vulnerableauth/validate");
logger.LogInformation("   GET    /api/admin/vulnerable");
logger.LogInformation("   GET    /api/admin/whoami/vulnerable");
logger.LogInformation("");
logger.LogInformation("✅ SEGUROS (Rechazan algoritmo 'none'):");
logger.LogInformation("   POST   /api/secureauth/login");
logger.LogInformation("   GET    /api/secureauth/validate");
logger.LogInformation("   GET    /api/admin/secure");
logger.LogInformation("   GET    /api/admin/whoami/secure");
logger.LogInformation("");
logger.LogInformation("👥 USUARIOS DE PRUEBA:");
logger.LogInformation("   • Usuario: usuario / Password: 123456 (Role: User)");
logger.LogInformation("   • Admin:   admin   / Password: admin123 (Role: Admin)");
logger.LogInformation("");
logger.LogInformation("🚀 Servidor iniciado en: http://localhost:5000");
logger.LogInformation("📖 Ver README.md para instrucciones de explotación");
logger.LogInformation("=".PadLeft(80, '='));

app.Run();
