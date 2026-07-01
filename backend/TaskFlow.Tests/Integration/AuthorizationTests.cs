using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskFlow.Api.Dtos;
using TaskFlow.Infrastructure;

namespace TaskFlow.Tests.Integration;

/// <summary>
/// End-to-end authorization tests over real HTTP against the in-process API. They prove the role
/// rules are enforced by the server (not just hidden in a UI): anonymous requests are rejected,
/// Viewers can read but not write, and Members/Managers can perform their permitted actions.
/// </summary>
public class AuthorizationTests : IClassFixture<TaskFlowFactory>
{
    private readonly TaskFlowFactory _factory;
    public AuthorizationTests(TaskFlowFactory factory) => _factory = factory;

    // Match the API's serialization: enums are emitted as strings.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<(HttpClient client, AuthResponse auth)> LoginAsync(string email)
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(email, DbSeeder.DemoPassword));
        resp.EnsureSuccessStatusCode();
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth);
    }

    [Fact]
    public async Task Anonymous_request_to_protected_endpoint_is_401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Login_with_seeded_account_returns_token()
    {
        var (_, auth) = await LoginAsync("maya@taskflow.dev");
        Assert.False(string.IsNullOrEmpty(auth.Token));
        Assert.Equal("maya@taskflow.dev", auth.User.Email);
    }

    [Fact]
    public async Task Viewer_can_read_projects()
    {
        var (client, _) = await LoginAsync("priya@taskflow.dev"); // Viewer
        var resp = await client.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Viewer_cannot_create_project_403()
    {
        var (client, auth) = await LoginAsync("priya@taskflow.dev"); // Viewer
        var resp = await client.PostAsJsonAsync("/api/projects",
            new CreateProjectRequest("Blocked", "should fail", auth.User.Id));
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Manager_can_create_project()
    {
        var (client, auth) = await LoginAsync("maya@taskflow.dev"); // Manager
        var resp = await client.PostAsJsonAsync("/api/projects",
            new CreateProjectRequest("Manager Project", "ok", auth.User.Id));
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
    }

    [Fact]
    public async Task Viewer_cannot_create_task_403()
    {
        var (viewer, _) = await LoginAsync("priya@taskflow.dev");
        var projectId = await FirstProjectIdAsync(viewer);

        var resp = await viewer.PostAsJsonAsync($"/api/projects/{projectId}/tasks",
            new CreateWorkItemRequest("Blocked", "", Domain.WorkItemPriority.Low, null, null));
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Member_can_create_task()
    {
        var (member, _) = await LoginAsync("devon@taskflow.dev"); // Member
        var projectId = await FirstProjectIdAsync(member);

        var resp = await member.PostAsJsonAsync($"/api/projects/{projectId}/tasks",
            new CreateWorkItemRequest("Member Task", "", Domain.WorkItemPriority.Medium, null, null));
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
    }

    private static async Task<Guid> FirstProjectIdAsync(HttpClient client)
    {
        var projects = await client.GetFromJsonAsync<List<ProjectDto>>("/api/projects", Json);
        return projects!.First().Id;
    }
}
