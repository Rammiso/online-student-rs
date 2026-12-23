using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Routing;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSrs.Api.Controllers;
using OnlineSrs.Tests.Infrastructure;

namespace OnlineSrs.Tests;

/// <summary>Role rules (BR-10). They run before any action, so no database is needed.</summary>
public class AuthorizationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static async Task<(HttpStatusCode Status, JsonElement Body)> Read(HttpResponseMessage response) =>
        (response.StatusCode, await response.Content.ReadFromJsonAsync<JsonElement>());

    private HttpClient ClientWith(string? roleName)
    {
        var client = factory.CreateClient();
        if (roleName is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.TokenFor(roleName));
        }
        return client;
    }

    [Fact]
    public async Task Me_without_a_token_is_401_problem_details()
    {
        var response = await ClientWith(null).GetAsync("/api/auth/me");
        var (status, body) = await Read(response);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.Equal("UNAUTHENTICATED", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_garbage_token_is_401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.token");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Theory]
    [InlineData("Applicant")]
    [InlineData("Registrar Officer")]
    public async Task Admin_endpoint_is_403_for_other_roles(string role)
    {
        var response = await ClientWith(role).GetAsync("/api/admin/registrars");
        var (status, body) = await Read(response);

        Assert.Equal(HttpStatusCode.Forbidden, status);
        Assert.Equal("FORBIDDEN", body.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("/api/admin/departments")]
    [InlineData("/api/admin/programs")]
    [InlineData("/api/admin/intakes")]
    public async Task Admin_setup_endpoints_refuse_applicants_and_registrars(string url)
    {
        foreach (var role in new[] { "Applicant", "Registrar Officer" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await ClientWith(role).GetAsync(url)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWith(null).GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("/api/registrar/applications")]
    [InlineData("/api/registrar/applications/1")]
    public async Task Registrar_endpoints_refuse_applicants_and_administrators(string url)
    {
        foreach (var role in new[] { "Applicant", "Administrator" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await ClientWith(role).GetAsync(url)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWith(null).GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/registrar/applications/1/approve")]
    [InlineData("POST", "/api/registrar/applications/1/open-review")]
    [InlineData("POST", "/api/applications/1/submit")]
    [InlineData("GET", "/api/notifications")]
    public async Task Decisions_and_applicant_actions_refuse_the_wrong_role(string method, string url)
    {
        var wrongRole = url.Contains("registrar") ? "Applicant" : "Registrar Officer";
        var response = await ClientWith(wrongRole).SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task The_document_file_is_closed_to_administrators() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await ClientWith("Administrator").GetAsync("/api/applications/1/documents/1/file")).StatusCode);

    [Fact]
    public async Task A_registrar_verification_with_a_bad_status_is_400_before_any_database_call()
    {
        var response = await ClientWith("Registrar Officer").PutAsJsonAsync("/api/registrar/applications/1/documents/1/verification",
            new { status = "Maybe" });
        var (status, body) = await Read(response);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("Status must be Verified or Not Valid.", body.GetProperty("errors").GetProperty("Status")[0].GetString());
    }

    [Theory]
    [InlineData("/api/applicant/profile")]
    [InlineData("/api/programs/open")]
    [InlineData("/api/applications")]
    public async Task Applicant_endpoints_refuse_staff_and_visitors(string url)
    {
        foreach (var role in new[] { "Registrar Officer", "Administrator" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await ClientWith(role).GetAsync(url)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWith(null).GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Lookups_need_a_signed_in_user() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWith(null).GetAsync("/api/lookups/regions")).StatusCode);

    [Fact]
    public async Task An_invalid_intake_is_400_with_the_deadline_message_before_any_database_call()
    {
        var response = await ClientWith("Administrator").PostAsJsonAsync("/api/admin/intakes",
            new { programId = 1, academicYear = "2027/2028", startDate = "2027-09-01", applicationDeadline = "2027-10-01", capacity = 30 });
        var (status, body) = await Read(response);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("The application deadline must be before the start date.",
            body.GetProperty("errors").GetProperty("ApplicationDeadline")[0].GetString());
    }

    [Fact]
    public async Task Admin_endpoint_without_a_token_is_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWith(null).GetAsync("/api/admin/registrars")).StatusCode);

    [Fact]
    public async Task Register_with_a_short_password_is_400_with_a_field_message()
    {
        var response = await ClientWith(null).PostAsJsonAsync("/api/auth/register",
            new { fullName = "Abebe Kebede", email = "abebe@mail.com", nationalId = "ID-1", password = "1234567" });
        var (status, body) = await Read(response);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("VALIDATION_FAILED", body.GetProperty("code").GetString());
        Assert.Contains("at least 8 characters", body.GetProperty("errors").GetProperty("Password")[0].GetString());
    }

    [Fact]
    public async Task Every_controller_action_states_its_access_rule()
    {
        var unprotected = typeof(Program).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any())
                .Where(m => !(t.GetCustomAttributes<AuthorizeAttribute>().Any() || t.GetCustomAttributes<AllowAnonymousAttribute>().Any()
                              || m.GetCustomAttributes<AuthorizeAttribute>().Any() || m.GetCustomAttributes<AllowAnonymousAttribute>().Any()))
                .Select(m => $"{t.Name}.{m.Name}"))
            .ToList();

        Assert.Empty(unprotected);
        await Task.CompletedTask;
    }
}
