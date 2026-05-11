using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Minio;
using VolunteerPortal.Domain.University;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Email;
using VolunteerPortal.Infrastructure.Identity;
using VolunteerPortal.Infrastructure.Options;
using VolunteerPortal.Infrastructure.Services;
using VolunteerPortal.Infrastructure.Storage;
using VolunteerPortal.Infrastructure.University;

namespace VolunteerPortal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<MinioOptions>(configuration.GetSection(MinioOptions.SectionName));
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        services.Configure<SeedAdminOptions>(configuration.GetSection(SeedAdminOptions.SectionName));
        services.Configure<SeedDemoOptions>(configuration.GetSection(SeedDemoOptions.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection")
                               ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services
            .AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.AddSingleton<JwtTokenService>();
        services.AddScoped<AuthService>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IObjectStorage, MinioObjectStorage>();
        services.AddScoped<IUniversityStudentRegistry, StubUniversityStudentRegistry>();
        services.AddScoped<EventPortalService>();
        services.AddScoped<NewsPortalService>();
        services.AddScoped<DonationPortalService>();
        services.AddScoped<ReportPortalService>();
        services.AddScoped<AdminPortalService>();
        services.AddScoped<DirectoryService>();

        services.AddHttpClient("demo-seed", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(45);
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "VolunteerPortal-DemoSeed/1.0");
        });

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

        services.AddAuthorization();
        services.AddSingleton<IPostConfigureOptions<JwtBearerOptions>, JwtBearerPostConfigure>();

        services.AddSingleton<IMinioClient>(_ =>
        {
            var o = _.GetRequiredService<Microsoft.Extensions.Options.IOptions<MinioOptions>>().Value;
            var (host, port) = ParseEndpoint(o.Endpoint, o.UseSsl);
            var client = new MinioClient()
                .WithEndpoint(host, port)
                .WithCredentials(o.AccessKey, o.SecretKey);
            if (o.UseSsl)
                client = client.WithSSL();
            return client.Build();
        });

        return services;
    }

    private static (string Host, int Port) ParseEndpoint(string endpoint, bool useSsl)
    {
        var ep = endpoint.Trim();
        var defaultPort = useSsl ? 443 : 80;
        if (!ep.Contains(':', StringComparison.Ordinal))
            return (ep, defaultPort);
        var idx = ep.LastIndexOf(':');
        var host = ep[..idx];
        var portPart = ep[(idx + 1)..];
        if (!int.TryParse(portPart, out var port))
            port = defaultPort;
        return (host, port);
    }

    private sealed class JwtBearerPostConfigure : IPostConfigureOptions<JwtBearerOptions>
    {
        private readonly JwtTokenService _jwt;

        public JwtBearerPostConfigure(JwtTokenService jwt) => _jwt = jwt;

        public void PostConfigure(string? name, JwtBearerOptions options)
        {
            if (name != JwtBearerDefaults.AuthenticationScheme)
                return;
            options.TokenValidationParameters = _jwt.BuildValidationParameters();
        }
    }
}
