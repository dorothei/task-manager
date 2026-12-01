using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Serialization;
using System.Text;
using System.Reflection;
using TaskManager.Api.Data;
using TaskManager.Api.Models;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var databaseProvider = builder.Environment.IsProduction() ? "Postgres" : builder.Configuration["Database:Provider"] ?? "Sqlite";
var usePostgres = databaseProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase);

if (usePostgres)
{
    var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL")
        ?? (builder.Environment.IsDevelopment() ? builder.Configuration.GetConnectionString("DefaultConnection") : null)
        ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection or DATABASE_URL.");

    if (connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) || connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        var uri = new Uri(connectionString);
        if (!string.IsNullOrEmpty(uri.Query))
            throw new InvalidOperationException("DATABASE_URL query parameters are not supported; use an Npgsql connection string if needed.");
        var credentials = uri.UserInfo.Split(':', 2);
        connectionString = new NpgsqlConnectionStringBuilder { Host = uri.Host, Port = uri.Port > 0 ? uri.Port : 5432, Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')), Username = Uri.UnescapeDataString(credentials[0]), Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : string.Empty }.ConnectionString;
    }
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
    dataSourceBuilder.MapEnum<WorkspaceRole>("workspace_role");
    dataSourceBuilder.MapEnum<ProjectStatus>("project_status");
    dataSourceBuilder.MapEnum<TaskManager.Api.Models.TaskStatus>("task_status");
    dataSourceBuilder.MapEnum<TaskPriority>("task_priority");
    var dataSource = dataSourceBuilder.Build();

    builder.Services.AddSingleton(dataSource);
    builder.Services.AddDbContext<TaskManagerDbContext>(options => options.UseNpgsql(dataSource));
}
else
{
    var sqlitePath = Path.Combine(builder.Environment.ContentRootPath, "taskmanager.db");
    builder.Services.AddDbContext<TaskManagerDbContext>(options => options.UseSqlite($"Data Source={sqlitePath}"));
}
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var jwtKey = builder.Configuration["Jwt:Key"] ?? Environment.GetEnvironmentVariable("JWT_KEY");
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Configure Jwt:Key with at least 32 bytes before starting the API.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "TaskManager.Api",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "TaskManager.Frontend",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordHasher<User>, Microsoft.AspNetCore.Identity.PasswordHasher<User>>();
var frontendOrigin = builder.Configuration["FRONTEND_ORIGIN"];
if (builder.Environment.IsProduction() && string.IsNullOrWhiteSpace(frontendOrigin))
    throw new InvalidOperationException("Configure FRONTEND_ORIGIN.");
var origins = builder.Environment.IsDevelopment() ? new[] { "http://localhost:5173", "https://localhost:5173" } : new[] { frontendOrigin!.TrimEnd('/') };
builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
    policy.WithOrigins(origins)
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Введите access token, полученный через /api/auth/login или /api/auth/register.",
    });
    options.OperationFilter<BearerSecurityOperationFilter>();
});
builder.Services.AddScoped<TaskManager.Api.Services.TaskService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
    await DatabaseSeeder.SeedAsync(app.Services);

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    context.Response.ContentType = "application/json";

    var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    if (exception is NpgsqlException or InvalidOperationException { InnerException: NpgsqlException })
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await context.Response.WriteAsJsonAsync(new
        {
            message = "База данных недоступна."
        });
        return;
    }

    await context.Response.WriteAsJsonAsync(new { message = "Внутренняя ошибка сервера." });
}));

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (TaskManagerDbContext db, CancellationToken ct) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync(ct)) return Results.StatusCode(503);
        if (!db.Database.IsNpgsql()) return Results.Ok(new { status = "ok" });
        var exists = await db.Database.SqlQueryRaw<int>("SELECT 1 AS \"Value\" FROM owl_schema_version WHERE version = 1").AnyAsync(ct);
        return exists ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503);
    }
    catch { return Results.StatusCode(503); }
});
app.MapControllers();

app.Run();

public sealed class BearerSecurityOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var hasAuthorization = context.MethodInfo.GetCustomAttributes<AuthorizeAttribute>(true).Any()
            || context.MethodInfo.DeclaringType?.GetCustomAttributes<AuthorizeAttribute>(true).Any() == true;
        if (!hasAuthorization)
            return;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [],
        });
    }
}
