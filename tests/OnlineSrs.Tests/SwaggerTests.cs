using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using OnlineSrs.Tests.Infrastructure;

namespace OnlineSrs.Tests;

public class SwaggerTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Swagger_document_lists_health_endpoint_and_jwt_authorize_button()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var doc = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(doc.GetProperty("paths").TryGetProperty("/api/health", out var health));

        // XML comments reach the document.
        var summary = health.GetProperty("get").GetProperty("summary").GetString();
        Assert.Contains("SQL Server", summary);

        var bearer = doc.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        Assert.Equal("JWT", bearer.GetProperty("bearerFormat").GetString());
    }

    [Fact]
    public async Task Swagger_ui_page_is_served()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
