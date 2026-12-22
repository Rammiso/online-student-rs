using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Infrastructure.Security;
using OnlineSrs.Api.Rules;

namespace OnlineSrs.Api.Data.Seed;

/// <summary>
/// Development only. Creates the first administrator, so the protected endpoints can be tried in Swagger.
/// The password comes from configuration (Seed:AdminPassword, for example Seed__AdminPassword in .env) and is
/// never in the repository. Without a password nothing is created.
/// </summary>
public static class DevelopmentSeeder
{
    public static async Task SeedAdministratorAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:AdminPassword is not set, so no administrator account was created.");
            return;
        }

        if (PasswordPolicy.Validate(password) is { } problem)
        {
            logger.LogWarning("Seed:AdminPassword was ignored. {Problem}", problem);
            return;
        }

        var email = EmailNormalizer.Normalize(configuration["Seed:AdminEmail"] ?? "admin@srs.local");
        var fullName = configuration["Seed:AdminFullName"] ?? "System Administrator";

        var db = services.GetRequiredService<AppDbContext>();
        if (await db.UserAccounts.AnyAsync(u => u.Email == email))
        {
            return;
        }

        db.UserAccounts.Add(new UserAccount
        {
            RoleId = RoleIds.Administrator,
            FullName = fullName,
            Email = email,
            PasswordHash = services.GetRequiredService<IPasswordHasher>().Hash(password)
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Development administrator {Email} created.", email);
    }
}
