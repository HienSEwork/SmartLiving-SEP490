using System.Net.Http.Json;

namespace SmartLiving.BLL.Integrations.Ai;

public sealed record AiDiagnosisResult(string FaultLabel, double Confidence, IReadOnlyList<string> Guidance, bool RequiresTechnician);

/// <summary>Server-to-server client of the AI System (FE-21). Clients never call the AI System directly.</summary>
public interface IAiDiagnosisClient
{
    Task<AiDiagnosisResult> DiagnoseAsync(Stream image, string? description, CancellationToken cancellationToken);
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
                      ?? new DiagnosisPayload("UNKNOWN", 0, Array.Empty<string>(), false);
        return new AiDiagnosisResult(payload.issue_type, payload.confidence, payload.guidance, payload.requires_technician);
    }

#pragma warning disable IDE1006, CA1707 // property names mirror the AI System's snake_case JSON
    private sealed record DiagnosisPayload(string issue_type, double confidence, IReadOnlyList<string> guidance, bool requires_technician);
#pragma warning restore IDE1006, CA1707
}
