using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskFlow.Api.Dtos;
using TaskFlow.Infrastructure;

namespace TaskFlow.Tests.Integration;

/// <summary>
/// The analytics endpoints are restricted to Manager/Admin (AuthPolicies.ViewAnalytics). These tests
/// prove the policy is enforced over real HTTP, and that the endpoints respond gracefully (200, not
/// 500) when the ETL-built analytics store isn't present in the test environment.
/// </summary>
public class AnalyticsAuthorizationTests : IClassFixture<TaskFlowFactory>
{
    private readonly TaskFlowFactory _factory;
    public AnalyticsAuthorizationTests(TaskFlowFactory factory) => _factory = factory;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<HttpClient> LoginAsync(string email)
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, DbSeeder.DemoPassword));
        resp.EnsureSuccessStatusCode();
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }

    [Fact]
    public async Task Anonymous_gets_401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/analytics/throughput");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Theory]
    [InlineData("priya@taskflow.dev")] // Viewer
    [InlineData("devon@taskflow.dev")] // Member
    public async Task Below_manager_gets_403(string email)
    {
        var client = await LoginAsync(email);
        foreach (var path in new[] { "throughput", "cycle-time", "workload" })
        {
            var resp = await client.GetAsync($"/api/analytics/{path}");
            Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        }
    }

    [Theory]
    [InlineData("maya@taskflow.dev")] // Manager
    [InlineData("sam@taskflow.dev")]  // Admin
    public async Task Manager_and_admin_get_200_even_without_analytics_store(string email)
    {
        var client = await LoginAsync(email);
        foreach (var path in new[] { "throughput", "cycle-time", "workload" })
        {
            var resp = await client.GetAsync($"/api/analytics/{path}");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }
    }
}
