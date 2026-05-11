using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit;

namespace VolunteerPortal.Api.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class HealthEndpointTests : IAsyncLifetime
{
    private PostgreSqlContainer _pg = null!;
    private WebApplicationFactory<Program> _factory = null!;

    public async Task InitializeAsync()
    {
        _pg = new PostgreSqlBuilder().Build();
        await _pg.StartAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:DefaultConnection", _pg.GetConnectionString());
            b.UseSetting("SeedAdmin:Email", "");
            b.UseSetting("SeedAdmin:Password", "");
            b.UseSetting("Jwt:SigningKey", new string('b', 48));
            b.UseSetting("Minio:Endpoint", "127.0.0.1:1");
            b.UseSetting("Minio:AccessKey", "x");
            b.UseSetting("Minio:SecretKey", "x");
            b.UseSetting("Minio:Bucket", "portal-media");
            b.UseSetting("Minio:UseSsl", "false");
        });
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _pg.DisposeAsync();
    }

    [Fact]
    public async Task Health_returns_ok()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/health");
        res.IsSuccessStatusCode.Should().BeTrue();
    }
}
