using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskFlow.Api.Dtos;
using TaskFlow.Infrastructure;

namespace TaskFlow.Tests.Integration;

/// <summary>
/// End-to-end tests for the GraphQL endpoint (M4) over real HTTP against the in-process API. They
/// prove: reads require authentication (same policy as REST), a single nested query returns the
/// whole project → tasks → comments/people graph, and the User password hash is not in the schema.
/// </summary>
public class GraphQlTests : IClassFixture<TaskFlowFactory>
{
    private readonly TaskFlowFactory _factory;
    public GraphQlTests(TaskFlowFactory factory) => _factory = factory;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<HttpClient> LoginAsync(string email)
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(email, DbSeeder.DemoPassword));
        resp.EnsureSuccessStatusCode();
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }

    private static async Task<JsonElement> PostGraphQlAsync(HttpClient client, string query)
    {
        var resp = await client.PostAsJsonAsync("/graphql", new { query });
        var body = await resp.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    // The integration DB is a process-wide shared in-memory database, so other test classes may add
    // projects. Target the specific seeded project by name to stay deterministic.
    private async Task<Guid> SeededProjectIdAsync(HttpClient client)
    {
        var projects = await client.GetFromJsonAsync<List<ProjectDto>>("/api/projects", Json);
        return projects!.Single(p => p.Name == "Website Relaunch").Id;
    }

    [Fact]
    public async Task Anonymous_graphql_query_is_rejected()
    {
        var client = _factory.CreateClient();
        var result = await PostGraphQlAsync(client, "{ projects { id } }");

        // HotChocolate returns an errors array (no data) when the ReadAccess policy is not satisfied.
        Assert.True(result.TryGetProperty("errors", out var errors));
        Assert.True(errors.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Nested_query_returns_project_with_tasks_comments_and_people()
    {
        var client = await LoginAsync("priya@taskflow.dev"); // Viewer — reads are allowed
        var projectId = await SeededProjectIdAsync(client);

        var query = $$"""
        {
          project(id: "{{projectId}}") {
            name
            owner { name }
            tasks {
              title
              status
              assignee { name }
              comments { body author { name } }
            }
          }
        }
        """;

        var result = await PostGraphQlAsync(client, query);
        Assert.False(result.TryGetProperty("errors", out _), "GraphQL response contained errors");

        var project = result.GetProperty("data").GetProperty("project");
        Assert.Equal("Website Relaunch", project.GetProperty("name").GetString());
        Assert.Equal("Maya Chen", project.GetProperty("owner").GetProperty("name").GetString());

        // >= 5 (not == 5): the process-wide shared DB may gain tasks created by other test classes.
        var tasks = project.GetProperty("tasks");
        Assert.True(tasks.GetArrayLength() >= 5);

        // "Build home page" is assigned to Devon and carries Maya's seeded comment — the nested graph.
        var homePage = tasks.EnumerateArray().Single(t => t.GetProperty("title").GetString() == "Build home page");
        Assert.Equal("Devon Park", homePage.GetProperty("assignee").GetProperty("name").GetString());
        var comment = homePage.GetProperty("comments").EnumerateArray().Single();
        Assert.Contains("hero", comment.GetProperty("body").GetString());
        Assert.Equal("Maya Chen", comment.GetProperty("author").GetProperty("name").GetString());
    }

    [Fact]
    public async Task User_type_does_not_expose_password_hash()
    {
        var client = await LoginAsync("priya@taskflow.dev");
        var result = await PostGraphQlAsync(client, "{ __type(name: \"User\") { fields { name } } }");

        var fieldNames = result.GetProperty("data").GetProperty("__type").GetProperty("fields")
            .EnumerateArray()
            .Select(f => f.GetProperty("name").GetString()!)
            .ToList();

        Assert.Contains("name", fieldNames);
        Assert.DoesNotContain(fieldNames, n => string.Equals(n, "passwordHash", StringComparison.OrdinalIgnoreCase));
    }
}
