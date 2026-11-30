namespace ClienteWpf.Config;

// Rutas de la API: si tus controladores usan otras, se cambian solo aquí
public static class Rutas
{
    public const string Login = "api/auth/login";
    public const string Register = "api/auth/register";
    public const string Titulos = "api/titulos";
    public const string Importar = "api/titulos/importar";         // + ?destino=memoria|mysql
    public const string Migrar = "api/import/migrar";     // memoria -> MySQL
    public const string Mcp = "api/mcp/consultar";
    public const string McpModoEnrutador = "api/mcp/modo-enrutador";
    public const string Configuracion = "api/configuracion";
    public const string ModoPersistencia = "api/configuracion/modo-persistencia";
}