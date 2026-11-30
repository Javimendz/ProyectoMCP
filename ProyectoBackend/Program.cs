using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ProyectoBackend.Database;
using ProyectoBackend.Model.DAO;
using ProyectoBackend.Options;
using ProyectoBackend.McpClient.Services;
using ProyectoBackend.Services;

namespace ProyectoBackend
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Al ejecutar desde el proyecto se observa el JSON original.
            // Si se ejecuta desde otra carpeta, se usa la copia junto al ejecutable.
            string configDirectory = File.Exists("appsettings.json")
                ? Directory.GetCurrentDirectory()
                : AppContext.BaseDirectory;
            Console.WriteLine($"Archivo observado: {Path.Combine(configDirectory, "appsettings.json")}");

            ConfigurationBuilder configBuilder = new();
            configBuilder.SetBasePath(configDirectory);
            configBuilder.AddJsonFile(path: "appsettings.json",
                optional: false,
                reloadOnChange: true);
            // Imprescindible en Docker, permite que Configuracion__X del compose sobrescriba el JSON
            configBuilder.AddEnvironmentVariables();
           

            if (builder.Environment.IsDevelopment()) // Configuramos la api key de gemini mediante secreto
                configBuilder.AddUserSecrets<Program>();
            IConfiguration configTree = configBuilder.Build();
            IServiceCollection services = builder.Services;

            // Patrón options para la configuración general
            builder.Services.AddOptions<ConfigModel>();
            builder.Services.Configure<ConfigModel>(configTree.GetSection("Configuracion"));
            builder.Services.AddSingleton<IOrchestrator, Orchestrator>();
            // Configuración de Autenticación JWT
            var jwtKey = configTree["Jwt:Key"] ?? "ClaveSecretaPorDefectoMuyLargaParaEvitarErrores123456";
            var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configTree["Jwt:Issuer"] ?? "ProyectoBackendNet",
                    ValidAudience = configTree["Jwt:Audience"] ?? "ProyectoClientesNet",
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes)
                };
            });

            // Persistencia: la conexión la configura AppDbContext en OnConfiguring
            builder.Services.AddDbContext<AppDbContext>();
            builder.Services.AddSingleton<TituloDaoDataSet>();
            builder.Services.AddScoped<TituloDaoEf>();
            builder.Services.AddScoped<ITituloDAO>(sp =>
                sp.GetRequiredService<IOrchestrator>().ResolveDAO(sp));

            // Servicio de importación de Kaggle
            builder.Services.AddScoped<IKaggleImportService, KaggleImportService>();
            builder.Services.AddScoped<McpChatService>();

            builder.Services.AddEndpointsApiExplorer();
            //builder.Services.AddSwaggerGen();

            // Configurado para API REST pura
            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            var app = builder.Build();

            // Crea el orquestador REAL de la API para que su suscripción OnChange siga viva
            app.Services.GetRequiredService<IOrchestrator>().Play();

            // Aplica las migraciones si se arranca en modo MySQL (con validación dual y try-catch)
            var config = app.Services.GetRequiredService<IOptionsMonitor<ConfigModel>>().CurrentValue;
            var modoPersistenciaStr = configTree["Configuracion:ModoPersistencia"] ?? string.Empty;

            if (modoPersistenciaStr.Equals("Mysql", StringComparison.OrdinalIgnoreCase) || config.ModoPersistencia == ModoPersistencia.Mysql)
            {
                try
                {
                    using var scope = app.Services.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    await dbContext.Database.MigrateAsync();
                    Console.WriteLine("¡Migraciones de Entity Framework aplicadas con éxito en MySQL!");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERROR CRÍTICO] No se pudieron aplicar las migraciones a MySQL: {ex.Message}");
                }
            }

            if (app.Environment.IsDevelopment())
                app.MapOpenApi();

            // Imprescindible: Authentication debe ir SIEMPRE antes de Authorization
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            app.Run();
        }
    }
}