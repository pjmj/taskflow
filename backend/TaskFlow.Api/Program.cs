using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Middleware;
using TaskFlow.Api.Services;
using TaskFlow.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ---- Serialization: emit enums as strings ("InProgress", not 1) ----
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ---- Database provider is chosen by configuration so local dev uses SQLite (zero infra)
//      while Azure uses SQL Server. Set Database:Provider = "SqlServer" + a connection string. ----
var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
builder.Services.AddDbContext<TaskFlowDbContext>(options =>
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
});

// ---- Application services ----
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IWorkItemService, WorkItemService>();
builder.Services.AddScoped<ICommentService, CommentService>();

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
app.MapControllers();

app.Run();

// Exposed so the integration/unit tests can reference the entry-point assembly.
public partial class Program { }
