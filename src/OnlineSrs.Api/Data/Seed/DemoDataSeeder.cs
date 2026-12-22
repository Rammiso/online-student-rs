using Microsoft.EntityFrameworkCore;
using OnlineSrs.Api.Data.Entities;
using OnlineSrs.Api.Infrastructure.Security;

namespace OnlineSrs.Api.Data.Seed;

/// <summary>
/// Development only. Adds sample data so every screen has something to show: two departments, three programs with required
/// documents, four intakes (one open, one closed, one nearly full, one with plenty of seats) and one account per role.
/// It runs only when <c>Seed:DemoPassword</c> is set, and it can run again: anything that already exists is left alone.
/// Dates are relative to today, so the open intake stays open and the closed one stays closed.
/// </summary>
public static class DemoDataSeeder
{
    public const string RegistrarEmail = "registrar@srs.local";
    public const string ApplicantEmail = "applicant@srs.local";
    public const string SeatHolderEmail = "seat.holder@srs.local";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var password = configuration["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Seed:DemoPassword is not set, so no demo data was added.");
            return;
        }

        var db = services.GetRequiredService<AppDbContext>();
        var hasher = services.GetRequiredService<IPasswordHasher>();
        var clock = services.GetRequiredService<TimeProvider>();
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        var computing = await EnsureDepartmentAsync(db, "Computing and Informatics");
        var business = await EnsureDepartmentAsync(db, "Business and Economics");

        var se = await EnsureProgramAsync(db, computing, "BSc Software Engineering", 4, 450, [1, 3, 4]);
        var infoSys = await EnsureProgramAsync(db, computing, "BSc Information Systems", 4, 400, [1, 2, 4]);
        var accounting = await EnsureProgramAsync(db, business, "BA Accounting and Finance", 4, 420, [1, 3]);

        var openDeadline = today.AddDays(120);
        var openStart = openDeadline.AddDays(30);
        var openYear = $"{openStart.Year}/{openStart.Year + 1}";
        var closedStart = new DateOnly(openStart.Year - 1, 9, 1);
        var closedYear = $"{closedStart.Year}/{closedStart.Year + 1}";

        await EnsureIntakeAsync(db, se, openYear, openStart, openDeadline, 30);
        await EnsureIntakeAsync(db, se, closedYear, closedStart, closedStart.AddDays(-30), 30);
        var nearlyFull = await EnsureIntakeAsync(db, infoSys, openYear, openStart, openDeadline, 2);
        await EnsureIntakeAsync(db, accounting, openYear, openStart, openDeadline, 50);

        var registrar = await EnsureUserAsync(db, hasher, RoleIds.RegistrarOfficer, "Hana Tesfaye", RegistrarEmail, null, password);
        var applicant = await EnsureUserAsync(db, hasher, RoleIds.Applicant, "Abebe Kebede", ApplicantEmail, "DEMO-NID-001", password);
        var seatHolder = await EnsureUserAsync(db, hasher, RoleIds.Applicant, "Selam Bekele", SeatHolderEmail, "DEMO-NID-002", password);

        await EnsureProfileAsync(db, applicant, 560m);
        await EnsureProfileAsync(db, seatHolder, 610m);

        // One seat of the nearly full intake is already taken, so it shows 1 seat left.
        if (!await db.Applications.AnyAsync(a => a.TrackingNumber == "APP-DEMO-00001"))
        {
            var app = new Application
            {
                TrackingNumber = "APP-DEMO-00001",
                ApplicantId = seatHolder,
                IntakeId = nearlyFull,
                StatusId = StatusIds.Approved,
                SubmittedAt = clock.GetUtcNow().UtcDateTime.AddDays(-10)
            };
            db.Applications.Add(app);
            await db.SaveChangesAsync();

            (byte? From, byte To, int? By)[] steps =
            [
                (null, StatusIds.Draft, seatHolder), (StatusIds.Draft, StatusIds.Submitted, seatHolder),
                (StatusIds.Submitted, StatusIds.UnderReview, registrar), (StatusIds.UnderReview, StatusIds.Approved, registrar)
            ];
            db.ApplicationStatusHistories.AddRange(steps.Select(s => new ApplicationStatusHistory
            {
                ApplicationId = app.ApplicationId, FromStatusId = s.From, ToStatusId = s.To, ChangedBy = s.By
            }));
            await db.SaveChangesAsync();
        }

        logger.LogInformation("Demo data is ready. Accounts: admin@srs.local, {Registrar}, {Applicant}.", RegistrarEmail, ApplicantEmail);
    }

    private static async Task<short> EnsureDepartmentAsync(AppDbContext db, string name)
    {
        var existing = await db.Departments.SingleOrDefaultAsync(d => d.DepartmentName == name);
        if (existing is not null)
        {
            return existing.DepartmentId;
        }

        var department = new Department { DepartmentName = name };
        db.Departments.Add(department);
        await db.SaveChangesAsync();
        return department.DepartmentId;
    }

    private static async Task<int> EnsureProgramAsync(
        AppDbContext db, short departmentId, string name, byte years, decimal minGrade, short[] requiredDocuments)
    {
        var existing = await db.Programs.SingleOrDefaultAsync(p => p.ProgramName == name);
        if (existing is not null)
        {
            return existing.ProgramId;
        }

        var program = new AcademicProgram { DepartmentId = departmentId, ProgramName = name, DurationYears = years, MinGrade12Result = minGrade };
        db.Programs.Add(program);
        await db.SaveChangesAsync();
        db.ProgramRequirements.AddRange(requiredDocuments.Select(id => new ProgramRequirement { ProgramId = program.ProgramId, DocumentTypeId = id }));
        await db.SaveChangesAsync();
        return program.ProgramId;
    }

    private static async Task<int> EnsureIntakeAsync(
        AppDbContext db, int programId, string academicYear, DateOnly start, DateOnly deadline, short capacity)
    {
        var existing = await db.Intakes.SingleOrDefaultAsync(i => i.ProgramId == programId && i.AcademicYear == academicYear);
        if (existing is not null)
        {
            return existing.IntakeId;
        }

        var intake = new Intake
        {
            ProgramId = programId, AcademicYear = academicYear, StartDate = start, ApplicationDeadline = deadline, Capacity = capacity
        };
        db.Intakes.Add(intake);
        await db.SaveChangesAsync();
        return intake.IntakeId;
    }

    private static async Task<int> EnsureUserAsync(
        AppDbContext db, IPasswordHasher hasher, byte roleId, string fullName, string email, string? nationalId, string password)
    {
        var existing = await db.UserAccounts.SingleOrDefaultAsync(u => u.Email == email);
        if (existing is not null)
        {
            return existing.UserId;
        }

        var user = new UserAccount
        {
            RoleId = roleId, FullName = fullName, Email = email, NationalId = nationalId, PasswordHash = hasher.Hash(password)
        };
        db.UserAccounts.Add(user);
        await db.SaveChangesAsync();
        return user.UserId;
    }

    private static async Task EnsureProfileAsync(AppDbContext db, int userId, decimal grade)
    {
        if (await db.ApplicantProfiles.AnyAsync(p => p.UserId == userId))
        {
            return;
        }

        var zoneId = await db.Zones.OrderBy(z => z.ZoneId).Select(z => z.ZoneId).FirstAsync();
        db.ApplicantProfiles.Add(new ApplicantProfile
        {
            UserId = userId, DateOfBirth = new DateOnly(2007, 3, 14), Gender = "Female", Phone = "+251911000000", ZoneId = zoneId,
            PreviousSchool = "Bole Preparatory School", GraduationYear = 2025, Grade12Result = grade, UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}
