namespace ProyectoBackend.Options

{
    public enum ModoPersistencia { Memoria, Mysql }
    public enum ModoEnrutadorMcp { Reglas, Llm }

    public class ConfigModel
    {
        public ModoPersistencia ModoPersistencia { get; set; } = ModoPersistencia.Memoria;
        public string CadenaConexionMysql { get; set; } = "";
        public ModoEnrutadorMcp ModoEnrutadorMcp { get; set; } = ModoEnrutadorMcp.Reglas;
        public string RutaCsvKaggle { get; set; } = "";
        public string McpServerUrl { get; set; } = "";
        public string GeminiApiKey { get; set; } = "";
        public string GeminiModel { get; set; } = "";
    }
}
