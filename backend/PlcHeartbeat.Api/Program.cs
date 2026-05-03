using PlcHeartbeat.Api.Options;
using PlcHeartbeat.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PlcOptions>(
    builder.Configuration.GetSection(PlcOptions.SectionName));

builder.Services.AddSingleton<HeartbeatStateHolder>();
builder.Services.AddHostedService<PlcPollingService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins is { Length: > 0 })
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else
        {
            // Handy on a lab/VM when the UI origin is not known yet; set Cors:AllowedOrigins to lock this down.
            policy.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Configuration.GetValue("App:UseHttpsRedirection", false))
{
    app.UseHttpsRedirection();
}

app.UseCors();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.UseAuthorization();
app.MapControllers();

app.Run();
