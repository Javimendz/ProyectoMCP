namespace ClienteWpf.Config;

// Valores de appsettings.json (patrón options: se enlazan con Bind)
public class ConfigModel
{
    public string ApiUrl { get; set; } = "http://localhost:5000";
    public string GroqApiKey { get; set; } = string.Empty;
    public string PiperVoice { get; set; } = string.Empty;
}
