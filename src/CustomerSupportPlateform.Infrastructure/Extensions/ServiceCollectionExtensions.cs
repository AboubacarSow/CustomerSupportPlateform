using Amazon.S3;
using Azure.Storage.Blobs;
using CustomerSupportPlateform.Infrastructure.Auth;
using CustomerSupportPlateform.Infrastructure.Ingestions;
using CustomerSupportPlateform.Infrastructure.Ingestions.ContentExtractors;
using CustomerSupportPlateform.Infrastructure.Interceptors;
using CustomerSupportPlateform.Infrastructure.Persistence;
using CustomerSupportPlateform.Infrastructure.Policies;
using CustomerSupportPlateform.Infrastructure.Processors;
using CustomerSupportPlateform.Infrastructure.PromptPreparation;
using CustomerSupportPlateform.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace CustomerSupportPlateform.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IApplicationDbContext>(serviceProvider =>
            serviceProvider.GetRequiredService<ApplicationDbContext>());

        var blobConnectionString = configuration["BlobStorage:ConnectionString"];
        ArgumentException.ThrowIfNullOrWhiteSpace(blobConnectionString);
        services.AddSingleton(new BlobServiceClient(blobConnectionString));
        services.AddScoped<IBlobStorage, BlobStorage>();
        services.AddDefaultAWSOptions(configuration.GetAWSOptions());
        services.AddAWSService<IAmazonS3>();
        services.AddScoped<ILocalStorage, LocalStorage>();

        // AI provider selection is configuration-driven (Ai:Provider), never "first registered".
        services.AddAiProvider(configuration);

        services.AddScoped<IContentCleaner, ContentCleaner>();
        services.AddScoped<IContentChunker, ContentChunker>();
        services.AddScoped<IVectorSearchSimilarity, VectorSearchSimilarity>();

        services.AddTransient<IContentExtractor, PdfExtractor>();
        services.AddTransient<IContentExtractor, DocxExtractor>();
        services.AddTransient<IContentExtractor, MarkDownExtractor>();

        services.AddScoped<ISaveChangesInterceptor, DispatchDomainEventInterceptor>();
        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();

        services.AddHttpClient("Ollama-Client", client =>
        {
            var endpoint = configuration["Ollama:Endpoint"];
            ArgumentException.ThrowIfNullOrEmpty(endpoint);
            client.BaseAddress = new Uri(endpoint);
            client.Timeout = TimeSpan.FromMinutes(10);
        }).AddPolicyHandler(OllamaPolicy.WaitAndTry);

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"),
                optionsBuilder => optionsBuilder.UseVector());
            options.AddInterceptors(serviceProvider.GetServices<ISaveChangesInterceptor>());
        });

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequireDigit = false;
            options.Password.RequiredLength = 8;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedAccount = false;
        })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IUserAuthService, UserAuthService>();
        services.AddScoped<IAuthTokenService, JwtTokenService>();
        services.AddScoped<RoleSeeder>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<JwtOptions>, JwtOptionsValidator>();

        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        // A short or empty key is only tolerated while the design-time tooling (dotnet ef) builds
        // the service provider; the API validates it at startup (see JwtOptionsValidator).
        var signingKey = string.IsNullOrWhiteSpace(jwt.SigningKey)
            ? "design-time-only-signing-key-not-used-at-runtime"
            : jwt.SigningKey;

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
                RoleClaimType = System.Security.Claims.ClaimTypes.Role
            };
        });

        services.AddAuthorization();

        services.Configure<OutboxProcessorOptions>(configuration.GetSection("Outbox"));
        services.AddHostedService<OutBoxMessageProcessor>();

        return services;
    }
}
