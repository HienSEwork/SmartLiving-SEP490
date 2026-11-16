using System.Net.Http.Json;

namespace SmartLiving.Infrastructure.Ai;

public sealed record AiDiagnosisResult(string FaultLabel, double Confidence, IReadOnlyList<string> Guidance, bool RequiresTechnician,
    string? Equipment = null);

public sealed record AiAnomalyResult(bool IsAnomaly, string? Severity, decimal Baseline, decimal DeviationPercent, string Message);

/// <summary>Server-to-server client of the AI System (FE-21). Clients never call the AI System directly.</summary>
public interface IAiDiagnosisClient
{
    Task<AiDiagnosisResult> DiagnoseAsync(Stream image, string? description, CancellationToken cancellationToken);

    Task<AiAnomalyResult> DetectAnomalyAsync(string utilityType, IReadOnlyList<decimal> readings, CancellationToken cancellationToken);
}

public sealed class AiDiagnosisHttpClient(HttpClient http) : IAiDiagnosisClient
{
    public async Task<AiDiagnosisResult> DiagnoseAsync(Stream image, string? description, CancellationToken cancellationToken)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(image), "image", "upload.jpg");
        if (!string.IsNullOrWhiteSpace(description))
        {
            content.Add(new StringContent(description), "description");
        }

        using var response = await http.PostAsync(new Uri("/api/v1/diagnosis", UriKind.Relative), content, cancellationToken);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<DiagnosisPayload>(cancellationToken)
                      ?? new DiagnosisPayload("UNKNOWN", 0, Array.Empty<string>(), false, null);
        return new AiDiagnosisResult(payload.issue_type, payload.confidence, payload.guidance, payload.requires_technician, payload.equipment);
    }

    public async Task<AiAnomalyResult> DetectAnomalyAsync(string utilityType, IReadOnlyList<decimal> readings, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(new Uri("/api/v1/anomaly", UriKind.Relative),
            new { utility_type = utilityType.ToUpperInvariant(), readings }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<AnomalyPayload>(cancellationToken)
                      ?? throw new InvalidOperationException("The AI System returned an empty anomaly result.");
        return new AiAnomalyResult(payload.is_anomaly, payload.severity, payload.baseline_median, payload.deviation_percent, payload.message);
    }

#pragma warning disable IDE1006, CA1707 // property names mirror the AI System's snake_case JSON
    private sealed record DiagnosisPayload(string issue_type, double confidence, IReadOnlyList<string> guidance, bool requires_technician,
        string? equipment);
    private sealed record AnomalyPayload(bool is_anomaly, string? severity, decimal baseline_median, decimal deviation_percent, string message);
#pragma warning restore IDE1006, CA1707
}
