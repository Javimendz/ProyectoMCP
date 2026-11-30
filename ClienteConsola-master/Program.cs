using ClienteConsola.Config;
using ClienteConsola.Services;
using ClienteConsola.Views;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// Cargar variables desde .env si existe
string envPath = File.Exists(".env") ? ".env" : Path.Combine(AppContext.BaseDirectory, ".env");
if (File.Exists(envPath))
{
    foreach (string linea in File.ReadAllLines(envPath))
    {
        string l = linea.Trim();
        if (string.IsNullOrEmpty(l) || l.StartsWith('#')) continue;
        int idx = l.IndexOf('=');
        if (idx <= 0) continue;
        string clave = l[..idx].Trim();
        string valor = l[(idx + 1)..].Trim().Trim('"');
        if (!string.IsNullOrEmpty(valor))
            Environment.SetEnvironmentVariable(clave, valor);
    }
}

// Misma lectura de configuración que el backend: appsettings.json con recarga
string dir = File.Exists("appsettings.json") ? Directory.GetCurrentDirectory() : AppContext.BaseDirectory;
IConfiguration cfg = new ConfigurationBuilder()
    .SetBasePath(dir)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();
ConfigModel config = cfg.Get<ConfigModel>() ?? new ConfigModel();

// Composición: Views -> Services -> ApiClient
var api = new ApiClient(config.ApiUrl);
var auth = new AuthService(api);

var login = new PantallaLogin(auth, config.ApiUrl);
var configService = new ConfiguracionService(api);

var menu = new MenuPrincipal(
    api, auth,
    new PantallaConfiguracion(configService),
    new PantallaImportacion(new ImportService(api), configService),
    new PantallaTitulos(new TituloService(api)),
    new PantallaMcp(new McpService(api), config));

// Flujo: login -> menú; si se cierra la sesión o caduca el token, vuelve al login
while (true)
{
    if (!await login.EjecutarAsync()) break;   // usuario vacío = salir
    if (await menu.EjecutarAsync()) break;     // "Salir" desde el menú
}

Console.WriteLine("Hasta pronto.");