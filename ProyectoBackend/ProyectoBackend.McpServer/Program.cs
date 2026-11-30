using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using ProyectoBackend.Database;
using ProyectoBackend.Model.DAO;
using ProyectoBackend.Options;

namespace ProyectoBackend.McpServer
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Configuration["AllowedHosts"] = "*";

            builder.Services.Configure<ConfigModel>(builder.Configuration.GetSection("Configuracion"));
            builder.Services.AddDbContext<AppDbContext>();
            builder.Services.AddSingleton<TituloDaoDataSet>();
            builder.Services.AddScoped<TituloDaoEf>();
            builder.Services.AddScoped<ITituloDAO>(sp =>
            {
                var cfg = sp.GetRequiredService<IOptionsMonitor<ConfigModel>>().CurrentValue;
                return cfg.ModoPersistencia == ModoPersistencia.Mysql
                    ? sp.GetRequiredService<TituloDaoEf>()
                    : sp.GetRequiredService<TituloDaoDataSet>();
            });

            builder.Services
                .AddMcpServer()
                .WithHttpTransport()
                .WithToolsFromAssembly();

            var app = builder.Build();
            app.MapMcp("/mcp");
            app.Run();
        }
    }
}
