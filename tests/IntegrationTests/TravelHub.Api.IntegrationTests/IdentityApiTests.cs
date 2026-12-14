using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Identity.Api;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// The token endpoint needs no database: it runs the real Identity service in memory,
/// issues a signed token, and the protected /identity/me endpoint reads it back.
/// </summary>
public sealed class IdentityApiTests : IDisposable
{
    private const string DemoPassword = "TravelHub!2026";
    private readonly WebApplicationFactory<IdentityApiEntryPoint> _factory = new();

    public void Dispose() => _factory.Dispose();

    private HttpClient Client => _factory.CreateClient();

    [Fact]
    public async Task Given_a_tenant_agent_When_it_asks_for_a_token_Then_it_gets_tenant_claims()
    {
        var token = await PasswordToken("agent@travelhub.test");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/identity/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadJson(response);
        Assert.Equal(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            body.GetProperty("tenant_id").GetGuid());
        Assert.Contains(
            "reservation.create",
            body.GetProperty("permissions").EnumerateArray().Select(item => item.GetString()));
    }

    [Fact]
    public async Task Given_a_wrong_password_When_a_token_is_requested_Then_it_returns_invalid_grant()
    {
        var response = await PasswordResponse("agent@travelhub.test", "not-the-password");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadJson(response);
        Assert.Equal("invalid_grant", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Given_a_refresh_token_When_it_is_used_twice_Then_the_second_use_fails()
    {
        var first = await TokenResponse("agent@travelhub.test", DemoPassword);
        var refreshToken = first.GetProperty("refresh_token").GetString();

        var firstRefresh = await Client.PostAsync(
            "/identity/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken!,
            }));

        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);

        var reuse = await Client.PostAsync(
            "/identity/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken!,
            }));

        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
        var body = await ReadJson(reuse);
        Assert.Equal("invalid_grant", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Given_a_service_client_When_it_uses_client_credentials_Then_it_gets_a_service_token()
    {
        var response = await Client.PostAsync(
            "/identity/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = "travelhub-service",
                ["client_secret"] = "service-secret-change-me",
            }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadJson(response);
        var accessToken = body.GetProperty("access_token").GetString();

        using var me = new HttpRequestMessage(HttpMethod.Get, "/identity/me");
        me.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var meResponse = await Client.SendAsync(me);
        var identity = await ReadJson(meResponse);

        Assert.Equal("service", identity.GetProperty("scope").GetString());
        Assert.Equal("travelhub-service", identity.GetProperty("subject").GetString());
    }

    [Fact]
    public async Task Given_a_bad_client_secret_When_client_credentials_are_used_Then_it_returns_invalid_client()
    {
        var response = await Client.PostAsync(
            "/identity/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = "travelhub-service",
                ["client_secret"] = "wrong",
            }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("invalid_client", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Given_no_token_When_the_identity_is_read_Then_it_returns_401()
    {
        var response = await Client.GetAsync("/identity/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<string> PasswordToken(string email)
    {
        var body = await TokenResponse(email, DemoPassword);
        return body.GetProperty("access_token").GetString()!;
    }

    private async Task<System.Text.Json.JsonElement> TokenResponse(string email, string password)
    {
        var response = await PasswordResponse(email, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ReadJson(response);
    }

    private Task<HttpResponseMessage> PasswordResponse(string email, string password) =>
        Client.PostAsync(
            "/identity/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["username"] = email,
                ["password"] = password,
            }));

    private static async Task<System.Text.Json.JsonElement> ReadJson(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return System.Text.Json.JsonDocument.Parse(body).RootElement.Clone();
    }
}
