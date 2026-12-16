using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Admin.Web.Models;
using Admin.Web.Security;
using Microsoft.AspNetCore.Components.Authorization;

namespace Admin.Web.Services;

public sealed record ApiError(string Message, string? Code, int StatusCode);

public sealed class ApiResult<T>(T? value, ApiError? error)
{
    public T? Value { get; } = value;

    public ApiError? Error { get; } = error;

    public bool IsSuccess => Error is null;
}

/// <summary>
/// The only way the Admin app talks to TravelHub. Every request goes to the YARP Gateway;
/// the client adds the JWT, refreshes it before expiry with the refresh token, and turns a
/// ProblemDetails answer into an error for the page. Tokens are never logged.
/// </summary>
public sealed partial class GatewayApiClient(
    IHttpClientFactory httpClientFactory,
    AuthenticationStateProvider authenticationStateProvider,
    IConfiguration configuration,
    ILogger<GatewayApiClient> logger) : IDisposable
{
    private const string ClientName = "gateway";
    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private string? _accessToken;
    private string? _refreshToken;
    private DateTimeOffset _expiresAt;
    private bool _initialized;

    public string GatewayBaseUrl =>
        (configuration["Gateway:BaseUrl"] ?? "http://localhost:18088").TrimEnd('/');

    public async Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(cancellationToken);
        using var response = await SendAsync(HttpMethod.Get, path, token, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    public async Task<ApiResult<T>> PostAsync<T>(
        string path,
        object? body = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(cancellationToken);
        using var response = await SendWithJsonAsync(path, body, idempotencyKey, token, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    public async Task<ApiResult<T>> UploadAsync<T>(
        string path,
        byte[] content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var token = await GetAccessTokenAsync(cancellationToken);
        using var response = await SendUploadAsync(path, content, fileName, contentType, token, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    /// <summary>Returns a valid access token for the SignalR connection.</summary>
    public Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default) =>
        EnsureTokenAsync(forceRefresh: false, cancellationToken);

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        string? token,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(ClientName);
        using var request = new HttpRequestMessage(method, path);
        SetBearer(request, token);

        var response = await client.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && _refreshToken is not null)
        {
            response.Dispose();
            var refreshed = await EnsureTokenAsync(forceRefresh: true, cancellationToken);
            using var retry = new HttpRequestMessage(method, path);
            SetBearer(retry, refreshed);
            response = await client.SendAsync(retry, cancellationToken);
        }

        LogResult(logger, method, path, response.StatusCode);
        return response;
    }

    private async Task<HttpResponseMessage> SendWithJsonAsync(
        string path,
        object? body,
        string? idempotencyKey,
        string? token,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(ClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = body is null ? null : JsonContent.Create(body),
        };
        SetBearer(request, token);
        AddIdempotencyKey(request, idempotencyKey);

        var response = await client.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && _refreshToken is not null)
        {
            response.Dispose();
            var refreshed = await EnsureTokenAsync(forceRefresh: true, cancellationToken);
            using var retry = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = body is null ? null : JsonContent.Create(body),
            };
            SetBearer(retry, refreshed);
            AddIdempotencyKey(retry, idempotencyKey);
            response = await client.SendAsync(retry, cancellationToken);
        }

        LogResult(logger, HttpMethod.Post, path, response.StatusCode);
        return response;
    }

    private async Task<HttpResponseMessage> SendUploadAsync(
        string path,
        byte[] content,
        string fileName,
        string contentType,
        string? token,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(ClientName);

        HttpResponseMessage Send(string? bearer)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path);
            var file = new ByteArrayContent(content);
            file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
            var form = new MultipartFormDataContent
            {
                { file, "file", fileName },
            };
            request.Content = form;
            SetBearer(request, bearer);
            return client.Send(request, cancellationToken);
        }

        var response = Send(token);

        if (response.StatusCode == HttpStatusCode.Unauthorized && _refreshToken is not null)
        {
            response.Dispose();
            var refreshed = await EnsureTokenAsync(forceRefresh: true, cancellationToken);
            response = Send(refreshed);
        }

        LogResult(logger, HttpMethod.Post, path, response.StatusCode);
        return response;
    }

    private async Task<ApiResult<T>> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                return Fail<T>("پاسخ خالی از سرور دریافت شد.", null, (int)response.StatusCode);
            }

            try
            {
                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return value is null
                    ? Fail<T>("پاسخ سرور قابل خواندن نبود.", null, (int)response.StatusCode)
                    : new ApiResult<T>(value, null);
            }
            catch (JsonException exception)
            {
                LogInvalidJson(logger, exception);
                return Fail<T>("قالب پاسخ سرور با کلاینت سازگار نیست.", null, (int)response.StatusCode);
            }
        }

        var error = await ReadProblemAsync(response, cancellationToken);
        return new ApiResult<T>(default, error);
    }

    private static async Task<ApiError> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;

        try
        {
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(text))
            {
                using var document = JsonDocument.Parse(text);
                var root = document.RootElement;
                var code = ReadString(root, "code");
                var message = ReadString(root, "detail") ?? ReadString(root, "title");
                if (!string.IsNullOrWhiteSpace(message))
                {
                    return new ApiError(message, code, statusCode);
                }
            }
        }
        catch (JsonException)
        {
            // The body was not ProblemDetails; fall back to the status code text.
        }

        var fallback = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "نشست منقضی شده است. دوباره وارد شوید.",
            HttpStatusCode.Forbidden => "برای این عملیات مجوز ندارید.",
            HttpStatusCode.NotFound => "مورد درخواستی پیدا نشد یا به مستأجر شما تعلق ندارد.",
            _ => $"خطای سرور با کد {(int)response.StatusCode}.",
        };

        return new ApiError(fallback, null, statusCode);
    }

    private async Task<string?> EnsureTokenAsync(bool forceRefresh, CancellationToken cancellationToken)
    {
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            if (!_initialized)
            {
                var state = await authenticationStateProvider.GetAuthenticationStateAsync();
                var user = state.User;
                _accessToken = user.FindFirst(TravelHubClaims.AccessToken)?.Value;
                _refreshToken = user.FindFirst(TravelHubClaims.RefreshToken)?.Value;

                if (long.TryParse(user.FindFirst(TravelHubClaims.TokenExpiresAt)?.Value, out var expiry))
                {
                    _expiresAt = DateTimeOffset.FromUnixTimeSeconds(expiry);
                }

                _initialized = true;
            }

            var expiresSoon = _expiresAt <= DateTimeOffset.UtcNow.AddSeconds(30);

            if ((forceRefresh || string.IsNullOrWhiteSpace(_accessToken) || expiresSoon)
                && !string.IsNullOrWhiteSpace(_refreshToken))
            {
                await RefreshAsync(cancellationToken);
            }

            return _accessToken;
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient(ClientName);
            using var body = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = _refreshToken!,
            });

            using var response = await client.PostAsync("identity/token", body, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _refreshToken = null;
                LogRefreshFailed(logger, (int)response.StatusCode);
                return;
            }

            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
            var parsed = JwtClaimsReader.TryRead(token?.AccessToken);
            if (token is null || parsed is null)
            {
                return;
            }

            _accessToken = token.AccessToken;
            _refreshToken = token.RefreshToken ?? _refreshToken;
            _expiresAt = parsed.ExpiresAt > DateTimeOffset.UtcNow
                ? parsed.ExpiresAt
                : DateTimeOffset.UtcNow.AddSeconds(Math.Max(30, token.ExpiresIn));
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            LogRefreshException(logger, exception);
        }
    }

    private static void SetBearer(HttpRequestMessage request, string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    private static void AddIdempotencyKey(HttpRequestMessage request, string? idempotencyKey)
    {
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        }
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static ApiResult<T> Fail<T>(string message, string? code, int statusCode) =>
        new(default, new ApiError(message, code, statusCode));

    private static void LogResult(ILogger logger, HttpMethod method, string path, HttpStatusCode statusCode)
    {
        if ((int)statusCode >= 400)
        {
            LogGatewayError(logger, method.Method, path, (int)statusCode);
        }
    }

    public void Dispose() => _tokenGate.Dispose();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Gateway call {Method} {Path} returned {Status}.")]
    private static partial void LogGatewayError(ILogger logger, string method, string path, int status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Gateway answered with JSON the Admin client cannot read.")]
    private static partial void LogInvalidJson(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Token refresh failed with status {Status}.")]
    private static partial void LogRefreshFailed(ILogger logger, int status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Token refresh failed because the Gateway was not reachable or answered an invalid body.")]
    private static partial void LogRefreshException(ILogger logger, Exception exception);
}
