namespace ClienteConsola.Config;

public class ConfigModel
{
    public string ApiUrl { get; set; } = "http://localhost:5000";
    public string GroqApiKey { get; set; } = string.Empty;
    public string PiperVoice { get; set; } = string.Empty;
}