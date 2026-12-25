using System.Text.Json;

namespace CedarWeb.Client.Services;

public abstract class ApiClientBase
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected HttpClient Http { get; }

    protected ApiClientBase(HttpClient http)
    {
        Http = http;
    }

    protected static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        throw await BuildExceptionAsync(response, ct);
    }

    protected static async Task<ApiException> BuildExceptionAsync(HttpResponseMessage response, CancellationToken ct)
    {
        string? message = null;
        var errors = new Dictionary<string, string[]>();

        try
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                {
                    message = title.GetString();
                }
                else if (doc.RootElement.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                {
                    message = msg.GetString();
                }
                else if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                {
                    message = detail.GetString();
                }

                if (doc.RootElement.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in errs.EnumerateObject())
                    {
                        var list = new List<string>();
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in prop.Value.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String)
                                {
                                    list.Add(item.GetString()!);
                                }
                            }
                        }
                        else if (prop.Value.ValueKind == JsonValueKind.String)
                        {
                            list.Add(prop.Value.GetString()!);
                        }

                        errors[prop.Name] = list.ToArray();
                    }
                }
            }
        }
        catch
        {
            // Ignore body parse failures; fall back to the generic message below.
        }

        var fallback = $"请求失败（HTTP {(int)response.StatusCode} {response.ReasonPhrase}）";
        return new ApiException(message ?? fallback, errors);
    }
}
