using System.Net;
using System.Net.Http.Json;
using CoMind.Application.Features.Sync.Commands.ProcessSync;
using CoMind.Domain.Enums;
using CoMind.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CoMind.Web.IntegrationTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WebIntegrationTestCollection
{
    public const string Name = "Web API integration tests";
}

[Collection(WebIntegrationTestCollection.Name)]
public sealed class WebApiIntegrationTests : IAsyncLifetime
{
    private const string AntiforgeryHeader = "X-CSRF-TOKEN";
    private const string AntiforgeryCookie = "__Host-CoMind-Antiforgery";
    private const string UsersEndpoint = "/api/Users";

    private WebApplicationFactory<Program>? _factory;

    public async ValueTask InitializeAsync()
    {
        var ct = TestContext.Current.CancellationToken;

        var connectionString =
            Environment.GetEnvironmentVariable("COMIND_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "Environment variable COMIND_TEST_CONNECTION is not configured.");

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");

                builder.ConfigureTestServices(services =>
                {
                    services.AddDbContext<ApplicationDbContext>(
                        options => options.UseNpgsql(connectionString));
                });
            });

        await using var scope = _factory.Services.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await context.Database.MigrateAsync(ct);
    }

    public ValueTask DisposeAsync()
    {
        _factory?.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task GetAntiforgeryToken_ShouldReturnTokenAndCookie()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = CreateClient();

        using var response = await client.GetAsync(
            $"{UsersEndpoint}/antiforgery-token", ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.True(response.Headers.TryGetValues(
            "Set-Cookie", out var cookies));

        Assert.Contains(
            cookies!,
            cookie => cookie.StartsWith(
                $"{AntiforgeryCookie}=", StringComparison.Ordinal));

        var result = await response.Content
            .ReadFromJsonAsync<AntiforgeryTokenResponse>(ct);

        Assert.False(string.IsNullOrWhiteSpace(result?.Token));
    }

    [Fact]
    public async Task RegisterLoginLogout_ShouldCompleteAuthenticationFlow()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = CreateClient();

        await RegisterAndLoginAsync(client, ct);

        using var logoutResponse = await client.PostAsJsonAsync(
            $"{UsersEndpoint}/logout",
            new { },
            ct);

        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);
        
        var anonymousToken = await GetAntiforgeryTokenAsync(
            client, ct);

        client.DefaultRequestHeaders.Remove(AntiforgeryHeader);
        client.DefaultRequestHeaders.Add(
            AntiforgeryHeader, anonymousToken);

        using var syncResponse = await client.PostAsJsonAsync(
            "/api/Sync/",
            CreateTagSyncRequest(),
            ct);

        Assert.Equal(HttpStatusCode.Unauthorized, syncResponse.StatusCode);
    }

    [Fact]
    public async Task Sync_ShouldRejectRequestWithoutAntiforgeryToken()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = CreateClient();

        await RegisterAndLoginAsync(client, ct);

        client.DefaultRequestHeaders.Remove(AntiforgeryHeader);

        using var response = await client.PostAsJsonAsync(
            "/api/Sync/",
            CreateTagSyncRequest(),
            ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Sync_ShouldRejectRequestWithInvalidAntiforgeryToken()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = CreateClient();

        await RegisterAndLoginAsync(client, ct);

        client.DefaultRequestHeaders.Remove(AntiforgeryHeader);
        client.DefaultRequestHeaders.Add(
            AntiforgeryHeader, "invalid-antiforgery-token");

        using var response = await client.PostAsJsonAsync(
            "/api/Sync/",
            CreateTagSyncRequest(),
            ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Sync_ShouldProcessRequestWithValidAuthenticationAndToken()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = CreateClient();

        await RegisterAndLoginAsync(client, ct);

        using var response = await client.PostAsJsonAsync(
            "/api/Sync/",
            CreateTagSyncRequest(),
            ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<SyncResponseDto>(ct);

        Assert.NotNull(result);
        Assert.Single(result.Results);
        Assert.Equal(
            SyncResultStatus.Applied,
            result.Results[0].Status);
    }

    private HttpClient CreateClient()
    {
        return (_factory ?? throw new InvalidOperationException(
                "WebApplicationFactory is not initialized."))
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = true
            });
    }

    private static async Task RegisterAndLoginAsync(
        HttpClient client,
        CancellationToken cancellationToken)
    {
        var token = await GetAntiforgeryTokenAsync(
            client, cancellationToken);

        client.DefaultRequestHeaders.Remove(AntiforgeryHeader);
        client.DefaultRequestHeaders.Add(AntiforgeryHeader, token);

        var email = $"web-test-{Guid.NewGuid():N}@example.com";
        const string password = "CoMind!Test123";

        using var registrationResponse = await client.PostAsJsonAsync(
            $"{UsersEndpoint}/register",
            new
            {
                email,
                password
            },
            cancellationToken);

        Assert.True(
            registrationResponse.IsSuccessStatusCode,
            await registrationResponse.Content.ReadAsStringAsync(
                cancellationToken));

        using var loginResponse = await client.PostAsJsonAsync(
            $"{UsersEndpoint}/login?useCookies=true",
            new
            {
                email,
                password
            },
            cancellationToken);

        Assert.True(
            loginResponse.IsSuccessStatusCode,
            await loginResponse.Content.ReadAsStringAsync(
                cancellationToken));
        
        var authenticatedToken = await GetAntiforgeryTokenAsync(
            client, cancellationToken);

        client.DefaultRequestHeaders.Remove(AntiforgeryHeader);
        client.DefaultRequestHeaders.Add(
            AntiforgeryHeader, authenticatedToken);
    }

    private static async Task<string> GetAntiforgeryTokenAsync(
        HttpClient client,
        CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(
            $"{UsersEndpoint}/antiforgery-token",
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<AntiforgeryTokenResponse>(
                cancellationToken);

        return result?.Token
            ?? throw new InvalidOperationException(
                "Antiforgery token was not returned.");
    }

    private static SyncRequestDto CreateTagSyncRequest()
    {
        var now = DateTimeOffset.UtcNow;

        var snapshot = new TagSnapshotDto(
            Name: $"web-test-{Guid.NewGuid():N}",
            Color: null,
            IsDeleted: false,
            CreatedAt: now,
            CreatedBy: null,
            UpdatedAt: now,
            UpdatedBy: null,
            DeletedAt: null,
            DeletedBy: null);

        var operation = new SyncOperationDto(
            OperationId: Guid.NewGuid(),
            EntityId: Guid.NewGuid(),
            EntityType: SyncEntityType.Tag,
            OperationType: OperationType.Create,
            BaseVersion: 0,
            Snapshot: new SyncSnapshotDto(
                Note: null,
                Tag: snapshot,
                Comment: null));

        return new SyncRequestDto([operation]);
    }

    private sealed record AntiforgeryTokenResponse(string Token);
}
