using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using OnlineSrs.Api.Data;
using OnlineSrs.Api.Data.Seed;
using OnlineSrs.Api.Infrastructure.Email;
using OnlineSrs.Api.Infrastructure.Files;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Api.Infrastructure.Validation;
using OnlineSrs.Api.Services;
using OnlineSrs.Api.Infrastructure.Errors;
using OnlineSrs.Api.Infrastructure.Health;
using OnlineSrs.Api.Infrastructure.Swagger;

// Local development only: load the repository-root .env (gitignored) so the API and
// docker compose read the same settings. Existing environment variables win over the file.
if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
        "Development", StringComparison.OrdinalIgnoreCase))
{
    try
    {
        Env.NoClobber().TraversePath().Load();
    }
    catch (FileNotFoundException)
    {
        // No .env file: settings must come from environment variables or user-secrets.
    }
}

const string CorsPolicyName = "FrontEnd";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>());
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddJwtSecurity(builder.Configuration);
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IRegistrarService, RegistrarService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IProgramService, ProgramService>();
builder.Services.AddScoped<IIntakeService, IntakeService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<IApplicantProfileService, ApplicantProfileService>();
builder.Services.AddScoped<IProgramCatalogService, ProgramCatalogService>();
builder.Services.AddScoped<ApplicationAccess>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddScoped<ApplicationDetailLoader>();
builder.Services.AddScoped<StatusChangedHandler>();
builder.Services.AddScoped<ApplicationWorkflowService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IRegistrarReviewService, RegistrarReviewService>();
builder.Services.AddScoped<ISeatResponseService, SeatResponseService>();
builder.Services.AddScoped<IAdmissionLetterService, AdmissionLetterService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();

var emailOptions = builder.Configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>() ?? new EmailOptions();
builder.Services.AddSingleton(emailOptions);
if (string.Equals(emailOptions.Provider, "Smtp", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, LoggingEmailSender>();
}

// Error contract: every error is ProblemDetails with a "code" (see ErrorCodes).
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        var problem = context.ProblemDetails;
        var status = problem.Status ?? context.HttpContext.Response.StatusCode;
        problem.Extensions.TryAdd("code", ErrorCodes.ForStatus(status));
        problem.Extensions.TryAdd("traceId", System.Diagnostics.Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseSqlServer(DatabaseConnection.Resolve(sp.GetRequiredService<IConfiguration>())));

builder.Services.AddSingleton<IDatabaseHealthChecker, SqlServerHealthChecker>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services.AddSwaggerWithJwt();

var app = builder.Build();

// Development only: create or update the database on startup. Other environments apply the
// migrations explicitly (dotnet ef database update, or the script in docs/db/schema.sql).
// Set Database:AutoMigrate=false to turn this off, for example in tests.
if (app.Environment.IsDevelopment() && app.Configuration.GetValue("Database:AutoMigrate", true))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
    await DevelopmentSeeder.SeedAdministratorAsync(scope.ServiceProvider, app.Configuration,
        app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DevelopmentSeeder"));
    await DemoDataSeeder.SeedAsync(scope.ServiceProvider, app.Configuration,
        app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("DemoDataSeeder"));
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();

// Every controller action needs a signed-in user unless it is marked [AllowAnonymous] (BR-10).
// Set on the endpoints, not as a fallback policy, so an unknown route is still a 404.
app.MapControllers().RequireAuthorization();

app.Run();

// Makes the entry point visible to WebApplicationFactory in OnlineSrs.Tests.
public partial class Program;
