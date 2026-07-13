using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using TaskFlow.Api.Auth;
using TaskFlow.Api.GraphQL;
using TaskFlow.Api.GraphQL.Types;
using TaskFlow.Api.Middleware;
using TaskFlow.Api.Services;
using TaskFlow.Infrastructure;
using TaskFlow.Infrastructure.Analytics;

var builder = WebApplication.CreateBuilder(args);

// ---- Serialization: emit enums as strings ("InProgress", not 1) ----
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Let Swagger UI send "Authorization: Bearer <token>" so the secured endpoints are testable.
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the JWT returned by /api/auth/login."
    });
    c.AddSecurityRequirement(_ => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", null), new List<string>() }
    });
});

// ---- Authentication (JWT) & authorization (role-based policies) ----
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
{
    foreach (var (policy, roles) in AuthPolicies.RolesFor)
        options.AddPolicy(policy, p => p.RequireRole(roles));
});

builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// ---- Database provider is chosen by configuration so local dev uses SQLite (zero infra)
//      while Azure uses SQL Server. Set Database:Provider = "SqlServer" + a connection string. ----
var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
void ConfigureDb(DbContextOptionsBuilder options)
{
    if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
    }
    else
    {
        var cs = builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=taskflow.db";
        options.UseSqlite(cs);
    }
}

// Register a DbContext *factory* (HotChocolate resolves a short-lived context per request from it,
// which is the parallel-safe way to run GraphQL projections), plus a scoped delegating registration
// so controllers and services keep injecting a normal scoped TaskFlowDbContext as before.
builder.Services.AddDbContextFactory<TaskFlowDbContext>(ConfigureDb);
builder.Services.AddScoped<TaskFlowDbContext>(sp =>
    sp.GetRequiredService<IDbContextFactory<TaskFlowDbContext>>().CreateDbContext());

// ---- Analytics store (read-only): a separate SQLite database built by the Python ETL (M5).
//      Never migrated here — the ETL owns its schema; the API only reads it. ----
var analyticsCs = builder.Configuration.GetConnectionString("Analytics") ?? "Data Source=analytics.db";
builder.Services.AddDbContext<AnalyticsDbContext>(options => options.UseSqlite(analyticsCs));

// ---- Application services ----
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IWorkItemService, WorkItemService>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

// ---- GraphQL (HotChocolate) served at /graphql alongside REST (M4) ----
// A read-only schema: resolvers return IQueryable so [UseProjection] compiles a client's nested
// selection into a single EF Core SQL query. Reads require auth (Viewer+) via [Authorize] on Query.
builder.Services
    .AddGraphQLServer()
    .AddAuthorization()
    .AddQueryType<Query>()
    .AddType<ProjectType>()
    .AddType<UserType>()
    .AddProjections()
    .AddFiltering()
    .AddSorting()
    .RegisterDbContextFactory<TaskFlowDbContext>();

// ---- CORS for the React dev server (M3) ----
const string DevCors = "dev-cors";
builder.Services.AddCors(o => o.AddPolicy(DevCors, p => p
    .WithOrigins("http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

// ---- Apply migrations and seed demo data on startup ----
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>();
    db.Database.Migrate();
    DbSeeder.Seed(db);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(DevCors);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGraphQL();

// Lightweight, anonymous liveness probe used by the Docker/compose healthcheck (and future K8s).
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();

// Exposed so the integration/unit tests can reference the entry-point assembly.
public partial class Program { }
