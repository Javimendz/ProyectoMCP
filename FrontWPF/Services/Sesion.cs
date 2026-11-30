using ClienteWpf.Config;

namespace ClienteWpf.Services;

// Punto único donde viven la configuración y los servicios: todas las ventanas usan los mismos
// (un solo HttpClient y un solo token JWT para toda la aplicación)
public static class Sesion
{
    public static ConfigModel Config { get; private set; } = new ConfigModel();
    public static ApiClient Api { get; private set; } = null!;
    public static AuthService Auth { get; private set; } = null!;
    public static TituloService Titulos { get; private set; } = null!;
    public static ConfiguracionService Configuracion { get; private set; } = null!;
    public static ImportService Importacion { get; private set; } = null!;
    public static McpService Mcp { get; private set; } = null!;

    public static string Usuario { get; set; } = "";

    public static void Iniciar(ConfigModel config)
    {
        Config = config;
        Api = new ApiClient(config.ApiUrl);
        Auth = new AuthService(Api);
        Titulos = new TituloService(Api);
        Configuracion = new ConfiguracionService(Api);
        Importacion = new ImportService(Api);
        Mcp = new McpService(Api);
    }
}
