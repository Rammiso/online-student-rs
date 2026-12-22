using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OnlineSrs.Tests.Infrastructure;

namespace OnlineSrs.Tests;

public class HealthEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Health_returns_200_and_database_ok_when_sql_server_is_reachable()
    {
        factory.Database.Reachable = true;
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("healthy", body.GetProperty("status").GetString());
        Assert.Equal("ok", body.GetProperty("database").GetString());
    }

    [Fact]
    public async Task Health_returns_503_and_database_unreachable_when_sql_server_is_down()
    {
        factory.Database.Reachable = false;
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("unhealthy", body.GetProperty("status").GetString());
        Assert.Equal("unreachable", body.GetProperty("database").GetString());
    }

    [Fact]
    public async Task Unknown_route_returns_problem_details_with_code()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, body.GetProperty("status").GetInt32());
        Assert.Equal("NOT_FOUND", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Cors_allows_the_react_dev_origin_and_rejects_others()
    {
        var client = factory.CreateClient();

        var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        allowed.Headers.Add("Origin", "http://localhost:5173");
        var allowedResponse = await client.SendAsync(allowed);

        var blocked = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        blocked.Headers.Add("Origin", "http://evil.example");
        var blockedResponse = await client.SendAsync(blocked);

        Assert.Equal("http://localhost:5173",
            Assert.Single(allowedResponse.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.False(blockedResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
