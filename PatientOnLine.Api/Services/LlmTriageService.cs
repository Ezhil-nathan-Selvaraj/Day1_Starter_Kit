namespace PatientOnLine.Api.Services;

public record LlmTriageResult(string Category, string Severity, int Confidence, string Source);

public interface ILlmTriageService
{
    Task<LlmTriageResult?> TryTriageAsync(string text, CancellationToken ct);
}

public class MockLlmTriageService : ILlmTriageService
{
    private readonly IConfiguration _config;
    public MockLlmTriageService(IConfiguration config) => _config = config;

    public async Task<LlmTriageResult?> TryTriageAsync(string text, CancellationToken ct)
    {
        if (!_config.GetValue<bool>("Llm:Enabled")) return null;
        if (_config.GetValue<bool>("Llm:SimulateFailure"))
            throw new TimeoutException("Simulated LLM timeout");

        await Task.Delay(100, ct);
        var t = text.ToLowerInvariant();

        if (t.Contains("portal empty") || t.Contains("not reaching") || t.Contains("not visible") || t.Contains("missing data"))
            return new("Data Sync", "High", 85, "Llm");
        if (t.Contains("wrong dose") || t.Contains("therapy settings") || t.Contains("prescription mismatch"))
            return new("Prescription", "Critical", 95, "Llm");
        if (t.Contains("very slow") || t.Contains("hangs") || t.Contains("freezes"))
            return new("Performance", "Medium", 60, "Llm");

        return null;
    }
}
