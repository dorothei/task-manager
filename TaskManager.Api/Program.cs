using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using TaskManager.Api.Data;
using TaskManager.Api.Models;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var databaseProvider = builder.Configuration["Database:Provider"] ?? "Sqlite";
var usePostgres = databaseProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase);

if (usePostgres)
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? Environment.GetEnvironmentVariable("DATABASE_URL")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection or DATABASE_URL.");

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
builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
    policy.WithOrigins("http://localhost:5173", "https://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<TaskManager.Api.Services.TaskService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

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
            message = "База данных недоступна. Запустите PostgreSQL на localhost:5432 и повторите запрос."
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
app.UseAuthorization();

app.MapControllers();

app.Run();
