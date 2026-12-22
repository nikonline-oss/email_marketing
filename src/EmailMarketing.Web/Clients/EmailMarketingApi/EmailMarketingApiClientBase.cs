using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EmailMarketing.Web.Clients;

public abstract class EmailMarketingApiClientBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;

    protected EmailMarketingApiClientBase(HttpClient http)
    {
        _http = http;
    }

    protected HttpClient Http => _http;

    public Uri? BaseAddress => _http.BaseAddress;

    protected Task<T> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        return GetAsyncCore<T>(path, cancellationToken);
    }

    protected async Task<TResponse> PostJsonAsync<TRequest, TResponse>(
        string path,
        TRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await _http.PostAsJsonAsync(path, request, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    protected async Task<TResponse> PutJsonAsync<TRequest, TResponse>(
        string path,
        TRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await _http.PutAsJsonAsync(path, request, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    protected static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = $"API вернул ошибку {(int)response.StatusCode}.";

        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;

                if (root.TryGetProperty("detail", out var detail) &&
                    detail.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(detail.GetString()))
                {
                    message = detail.GetString()!;
                }
                else if (root.TryGetProperty("title", out var title) &&
                         title.ValueKind == JsonValueKind.String &&
                         !string.IsNullOrWhiteSpace(title.GetString()))
                {
                    message = title.GetString()!;
                }
            }
            catch (JsonException)
            {
                message = body.Trim();
            }
        }

        throw new EmailMarketingApiException((int)response.StatusCode, message);
    }

    private async Task<T> GetAsyncCore<T>(string path, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(path, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadResponseAsync<T>(response, cancellationToken);
    }

    private static async Task<T> ReadResponseAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        return result ?? throw new EmailMarketingApiException(
            (int)response.StatusCode,
            "API вернул пустой ответ.");
    }
}
