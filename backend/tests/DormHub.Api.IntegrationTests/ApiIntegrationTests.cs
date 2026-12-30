using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Testcontainers.PostgreSql;
namespace DormHub.Api.IntegrationTests;

public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder().WithImage("postgres:17-alpine").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
        builder.UseSetting("Jwt:Secret", new string('j', 40));
        builder.UseSetting("Qr:Secret", new string('q', 40));
    }

    public Task InitializeAsync() => _db.StartAsync();
    Task IAsyncLifetime.DisposeAsync() => _db.DisposeAsync().AsTask();

    public async Task<HttpClient> LoginAsync(string username)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { username, password = "Dorm@123" });
        response.EnsureSuccessStatusCode();
        var token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

public class ApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task AuditLogs_WhenNotAdmin_Returns403() =>
        (await (await factory.LoginAsync("student")).GetAsync("/api/v1/audit-logs")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

    [Fact]
    public async Task Scan_ValidThenRepeated_Returns200Then429()
    {
        var student = await factory.LoginAsync("student");
        var qr = await student.GetFromJsonAsync<JsonElement>("/api/v1/gate-passes/my-qr");
        var guard = await factory.LoginAsync("guard");
        var body = new { token = qr.GetProperty("token").GetString(), direction = "In" };
        (await guard.PostAsJsonAsync("/api/v1/gate-passes/scan", body)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await guard.PostAsJsonAsync("/api/v1/gate-passes/scan", body)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }
}
