namespace CodeExecutionLab.Configuration;

/// <summary>Konfiguracja ze zmiennych środowiskowych. Sekrety i adresy nigdy nie trafiają do runtime'u.</summary>
public sealed record LabSettings(
    string Provider,
    string EndpointUrl,
    string Model,
    string? ApiKey,
    string RuntimeName)
{
    public const string DefaultPcssUrl = "https://llm.hpc.psnc.pl/v1";
    public const string DefaultPcssModel = "DeepSeek-V3.1";
    public const string DefaultOllamaUrl = "http://localhost:11434";
    public const string DefaultOllamaModel = "llama3.1";

    public bool UsePcss => !string.IsNullOrWhiteSpace(ApiKey);

    public static LabSettings FromEnvironment()
    {
        var runtimeName = Environment.GetEnvironmentVariable("CODE_RUNTIME") ?? "python";
        var pcssApiKey = Environment.GetEnvironmentVariable("PCSS_API_KEY");

        if (!string.IsNullOrWhiteSpace(pcssApiKey))
        {
            return new LabSettings(
                Provider: "PCSS",
                EndpointUrl: Environment.GetEnvironmentVariable("PCSS_URL") ?? DefaultPcssUrl,
                Model: Environment.GetEnvironmentVariable("PCSS_MODEL") ?? DefaultPcssModel,
                ApiKey: pcssApiKey,
                RuntimeName: runtimeName);
        }

        return new LabSettings(
            Provider: "Ollama",
            EndpointUrl: Environment.GetEnvironmentVariable("OLLAMA_URL") ?? DefaultOllamaUrl,
            Model: Environment.GetEnvironmentVariable("OLLAMA_MODEL") ?? DefaultOllamaModel,
            ApiKey: null,
            RuntimeName: runtimeName);
    }
}
