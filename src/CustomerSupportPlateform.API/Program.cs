using Carter;
using CustomerSupportPlateform.API.Extensions;
using CustomerSupportPlateform.API.HealthChecks;
using CustomerSupportPlateform.API.Middlewares;
using CustomerSupportPlateform.Infrastructure.Auth;
using CustomerSupportPlateform.Infrastructure.Extensions;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Fail fast at startup when the JWT configuration is missing or weak.
builder.Services.AddOptions<CustomerSupportPlateform.Infrastructure.Auth.JwtOptions>()
    .ValidateOnStart();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Customer Support Platform API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new()
    {
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the accessToken returned by /api/auth/login."
    });

    options.AddSecurityRequirement(new()
    {
        {
            new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.AddDependencies(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database")
    .AddCheck<OllamaHealthCheck>("ollama");

builder.Services.AddHttpClient("Ollama-Health", client =>
{
    var endpoint = builder.Configuration["Ollama:Endpoint"];
    ArgumentException.ThrowIfNullOrEmpty(endpoint);
    client.BaseAddress = new Uri(endpoint);
    client.Timeout = TimeSpan.FromSeconds(5);
});

// CORS is driven by configuration (Cors:AllowedOrigins). "AllowAnyOrigin" is only used when
// no origin list is configured (development).
var allowedOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .ToArray();
builder.Services.AddCors(options =>
{
    options.AddPolicy("ChatWidget", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .WithMethods("GET", "POST")
                .WithHeaders("Content-Type", "X-API-KEY", "Authorization");
        }
        else
        {
            policy.AllowAnyOrigin()
                .WithMethods("GET", "POST")
                .WithHeaders("Content-Type", "X-API-KEY", "Authorization");
        }
    });
});

// Rate limiting for the public chat endpoint: fixed window per IP, configurable.
var chatPermits = builder.Configuration.GetValue("RateLimiting:ChatPermitsPerMinute", 20);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("chat", limiterOptions =>
    {
        limiterOptions.PermitLimit = chatPermits;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueLimit = 0;
        limiterOptions.AutoReplenishment = true;
    });
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            title = "Too many requests",
            detail = "You are sending too many messages. Please wait a moment and try again.",
            status = StatusCodes.Status429TooManyRequests
        }, cancellationToken);
    };
});

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseCors("ChatWidget");
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapCarter();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration.TotalMilliseconds
            })
        });
    }
}).AllowAnonymous();

app.Run();
