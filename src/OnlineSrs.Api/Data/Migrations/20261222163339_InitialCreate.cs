using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace OnlineSrs.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApplicationStatus",
                columns: table => new
                {
                    StatusId = table.Column<byte>(type: "tinyint", nullable: false),
                    StatusName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsFinal = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationStatus", x => x.StatusId);
                });

            migrationBuilder.CreateTable(
                name: "Department",
                columns: table => new
                {
                    DepartmentId = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Department", x => x.DepartmentId);
                });

            migrationBuilder.CreateTable(
                name: "DocumentType",
                columns: table => new
                {
                    DocumentTypeId = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentType", x => x.DocumentTypeId);
                });

            migrationBuilder.CreateTable(
                name: "Region",
                columns: table => new
                {
                    RegionId = table.Column<byte>(type: "tinyint", nullable: false),
                    RegionName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Region", x => x.RegionId);
                });

            migrationBuilder.CreateTable(
                name: "Role",
                columns: table => new
                {
                    RoleId = table.Column<byte>(type: "tinyint", nullable: false),
                    RoleName = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Role", x => x.RoleId);
                    table.CheckConstraint("CK_Role_RoleName", "[RoleName] IN (N'Applicant', N'Registrar Officer', N'Administrator')");
                });

            migrationBuilder.CreateTable(
                name: "StatusTransition",
                columns: table => new
                {
                    FromStatusId = table.Column<byte>(type: "tinyint", nullable: false),
                    ToStatusId = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatusTransition", x => new { x.FromStatusId, x.ToStatusId });
                    table.CheckConstraint("CK_StatusTransition_Different", "[FromStatusId] <> [ToStatusId]");
                    table.ForeignKey(
                        name: "FK_StatusTransition_ApplicationStatus_FromStatusId",
                        column: x => x.FromStatusId,
                        principalTable: "ApplicationStatus",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StatusTransition_ApplicationStatus_ToStatusId",
                        column: x => x.ToStatusId,
                        principalTable: "ApplicationStatus",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Program",
                columns: table => new
                {
                    ProgramId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<short>(type: "smallint", nullable: false),
                    ProgramName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DurationYears = table.Column<byte>(type: "tinyint", nullable: false),
                    MinGrade12Result = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Program", x => x.ProgramId);
                    table.CheckConstraint("CK_Program_DurationYears", "[DurationYears] BETWEEN 1 AND 8");
                    table.CheckConstraint("CK_Program_MinGrade12Result", "[MinGrade12Result] BETWEEN 0 AND 700");
                    table.ForeignKey(
                        name: "FK_Program_Department_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Department",
                        principalColumn: "DepartmentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Zone",
                columns: table => new
                {
                    ZoneId = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegionId = table.Column<byte>(type: "tinyint", nullable: false),
                    ZoneName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zone", x => x.ZoneId);
                    table.ForeignKey(
                        name: "FK_Zone_Region_RegionId",
                        column: x => x.RegionId,
                        principalTable: "Region",
                        principalColumn: "RegionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserAccount",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<byte>(type: "tinyint", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NationalId = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAccount", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserAccount_Role_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Role",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Intake",
                columns: table => new
                {
                    IntakeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgramId = table.Column<int>(type: "int", nullable: false),
                    AcademicYear = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ApplicationDeadline = table.Column<DateOnly>(type: "date", nullable: false),
                    Capacity = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Intake", x => x.IntakeId);
                    table.CheckConstraint("CK_Intake_AcademicYear", "[AcademicYear] LIKE '[0-9][0-9][0-9][0-9]/[0-9][0-9][0-9][0-9]'");
                    table.CheckConstraint("CK_Intake_Capacity", "[Capacity] > 0");
                    table.CheckConstraint("CK_Intake_Deadline", "[ApplicationDeadline] < [StartDate]");
                    table.ForeignKey(
                        name: "FK_Intake_Program_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Program",
                        principalColumn: "ProgramId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgramRequirement",
                columns: table => new
                {
                    ProgramId = table.Column<int>(type: "int", nullable: false),
                    DocumentTypeId = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramRequirement", x => new { x.ProgramId, x.DocumentTypeId });
                    table.ForeignKey(
                        name: "FK_ProgramRequirement_DocumentType_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalTable: "DocumentType",
                        principalColumn: "DocumentTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgramRequirement_Program_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Program",
                        principalColumn: "ProgramId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApplicantProfile",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: false),
                    Gender = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ZoneId = table.Column<short>(type: "smallint", nullable: false),
                    PreviousSchool = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    GraduationYear = table.Column<short>(type: "smallint", nullable: false),
                    Grade12Result = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicantProfile", x => x.UserId);
                    table.CheckConstraint("CK_ApplicantProfile_DateOfBirth", "[DateOfBirth] <= CAST(SYSUTCDATETIME() AS date)");
                    table.CheckConstraint("CK_ApplicantProfile_Gender", "[Gender] IN (N'Male', N'Female')");
                    table.CheckConstraint("CK_ApplicantProfile_Grade12Result", "[Grade12Result] BETWEEN 0 AND 700");
                    table.CheckConstraint("CK_ApplicantProfile_GraduationYear", "[GraduationYear] BETWEEN 2000 AND 2100");
                    table.ForeignKey(
                        name: "FK_ApplicantProfile_UserAccount_UserId",
                        column: x => x.UserId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicantProfile_Zone_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zone",
                        principalColumn: "ZoneId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Application",
                columns: table => new
                {
                    ApplicationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TrackingNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApplicantId = table.Column<int>(type: "int", nullable: false),
                    IntakeId = table.Column<int>(type: "int", nullable: false),
                    StatusId = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WaitlistedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Application", x => x.ApplicationId);
                    table.CheckConstraint("CK_Application_TrackingNumber", "[TrackingNumber] LIKE 'APP-%'");
                    table.ForeignKey(
                        name: "FK_Application_ApplicationStatus_StatusId",
                        column: x => x.StatusId,
                        principalTable: "ApplicationStatus",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Application_Intake_IntakeId",
                        column: x => x.IntakeId,
                        principalTable: "Intake",
                        principalColumn: "IntakeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Application_UserAccount_ApplicantId",
                        column: x => x.ApplicantId,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationDocument",
                columns: table => new
                {
                    DocumentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    DocumentTypeId = table.Column<short>(type: "smallint", nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    StoredFilePath = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    FileExtension = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    FileSizeKb = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    VerificationStatus = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Pending"),
                    ReviewNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    VerifiedBy = table.Column<int>(type: "int", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationDocument", x => x.DocumentId);
                    table.CheckConstraint("CK_ApplicationDocument_FileExtension", "[FileExtension] IN (N'pdf', N'jpg', N'png')");
                    table.CheckConstraint("CK_ApplicationDocument_FileSizeKb", "[FileSizeKb] BETWEEN 1 AND 5120");
                    table.CheckConstraint("CK_ApplicationDocument_VerificationStatus", "[VerificationStatus] IN (N'Pending', N'Verified', N'Not Valid')");
                    table.ForeignKey(
                        name: "FK_ApplicationDocument_Application_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Application",
                        principalColumn: "ApplicationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationDocument_DocumentType_DocumentTypeId",
                        column: x => x.DocumentTypeId,
                        principalTable: "DocumentType",
                        principalColumn: "DocumentTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationDocument_UserAccount_VerifiedBy",
                        column: x => x.VerifiedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationStatusHistory",
                columns: table => new
                {
                    HistoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    FromStatusId = table.Column<byte>(type: "tinyint", nullable: true),
                    ToStatusId = table.Column<byte>(type: "tinyint", nullable: false),
                    ChangedBy = table.Column<int>(type: "int", nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationStatusHistory", x => x.HistoryId);
                    table.CheckConstraint("CK_History_Note", "[ToStatusId] NOT IN (4, 6) OR ([Note] IS NOT NULL AND LEN(LTRIM(RTRIM([Note]))) > 0)");
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_ApplicationStatus_FromStatusId",
                        column: x => x.FromStatusId,
                        principalTable: "ApplicationStatus",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_ApplicationStatus_ToStatusId",
                        column: x => x.ToStatusId,
                        principalTable: "ApplicationStatus",
                        principalColumn: "StatusId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_Application_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Application",
                        principalColumn: "ApplicationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApplicationStatusHistory_UserAccount_ChangedBy",
                        column: x => x.ChangedBy,
                        principalTable: "UserAccount",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Enrollment",
                columns: table => new
                {
                    EnrollmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EnrolledAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrollment", x => x.EnrollmentId);
                    table.ForeignKey(
                        name: "FK_Enrollment_Application_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "Application",
                        principalColumn: "ApplicationId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notification",
                columns: table => new
                {
                    NotificationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HistoryId = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    EmailStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Pending"),
                    EmailSentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmailError = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notification", x => x.NotificationId);
                    table.CheckConstraint("CK_Notification_EmailStatus", "[EmailStatus] IN (N'Pending', N'Sent', N'Failed')");
                    table.ForeignKey(
                        name: "FK_Notification_ApplicationStatusHistory_HistoryId",
                        column: x => x.HistoryId,
                        principalTable: "ApplicationStatusHistory",
                        principalColumn: "HistoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ApplicationStatus",
                columns: new[] { "StatusId", "StatusName" },
                values: new object[,]
                {
                    { (byte)1, "Draft" },
                    { (byte)2, "Submitted" },
                    { (byte)3, "Under Review" },
                    { (byte)4, "Returned for Correction" },
                    { (byte)5, "Approved" }
                });

            migrationBuilder.InsertData(
                table: "ApplicationStatus",
                columns: new[] { "StatusId", "IsFinal", "StatusName" },
                values: new object[] { (byte)6, true, "Rejected" });

            migrationBuilder.InsertData(
                table: "ApplicationStatus",
                columns: new[] { "StatusId", "StatusName" },
                values: new object[] { (byte)7, "Waitlisted" });

            migrationBuilder.InsertData(
                table: "ApplicationStatus",
                columns: new[] { "StatusId", "IsFinal", "StatusName" },
                values: new object[,]
                {
                    { (byte)8, true, "Enrolled" },
                    { (byte)9, true, "Declined" }
                });

            migrationBuilder.InsertData(
                table: "DocumentType",
                columns: new[] { "DocumentTypeId", "DocumentName" },
                values: new object[,]
                {
                    { (short)1, "Grade 12 certificate" },
                    { (short)2, "Grade 12 national exam result" },
                    { (short)3, "National ID copy" },
                    { (short)4, "Passport size photo" }
                });

            migrationBuilder.InsertData(
                table: "Region",
                columns: new[] { "RegionId", "RegionName" },
                values: new object[,]
                {
                    { (byte)1, "Addis Ababa" },
                    { (byte)2, "Afar" },
                    { (byte)3, "Amhara" },
                    { (byte)4, "Benishangul-Gumuz" },
                    { (byte)5, "Central Ethiopia" },
                    { (byte)6, "Dire Dawa" },
                    { (byte)7, "Gambela" },
                    { (byte)8, "Harari" },
                    { (byte)9, "Oromia" },
                    { (byte)10, "Sidama" },
                    { (byte)11, "Somali" },
                    { (byte)12, "South Ethiopia" },
                    { (byte)13, "South West Ethiopia Peoples" },
                    { (byte)14, "Tigray" }
                });

            migrationBuilder.InsertData(
                table: "Role",
                columns: new[] { "RoleId", "RoleName" },
                values: new object[,]
                {
                    { (byte)1, "Applicant" },
                    { (byte)2, "Registrar Officer" },
                    { (byte)3, "Administrator" }
                });

            migrationBuilder.InsertData(
                table: "StatusTransition",
                columns: new[] { "FromStatusId", "ToStatusId" },
                values: new object[,]
                {
                    { (byte)1, (byte)2 },
                    { (byte)2, (byte)3 },
                    { (byte)3, (byte)4 },
                    { (byte)3, (byte)5 },
                    { (byte)3, (byte)6 },
                    { (byte)3, (byte)7 },
                    { (byte)4, (byte)2 },
                    { (byte)5, (byte)8 },
                    { (byte)5, (byte)9 },
                    { (byte)7, (byte)5 }
                });

            migrationBuilder.InsertData(
                table: "Zone",
                columns: new[] { "ZoneId", "RegionId", "ZoneName" },
                values: new object[,]
                {
                    { (short)1, (byte)1, "Arada" },
                    { (short)2, (byte)1, "Bole" },
                    { (short)3, (byte)1, "Kirkos" },
                    { (short)4, (byte)1, "Yeka" },
                    { (short)5, (byte)1, "Lideta" },
                    { (short)6, (byte)2, "Awsi (Zone 1)" },
                    { (short)7, (byte)2, "Kilbati (Zone 2)" },
                    { (short)8, (byte)2, "Gabi (Zone 3)" },
                    { (short)9, (byte)3, "North Gondar" },
                    { (short)10, (byte)3, "South Gondar" },
                    { (short)11, (byte)3, "West Gojjam" },
                    { (short)12, (byte)3, "East Gojjam" },
                    { (short)13, (byte)3, "North Wollo" },
                    { (short)14, (byte)3, "South Wollo" },
                    { (short)15, (byte)3, "North Shewa" },
                    { (short)16, (byte)4, "Assosa" },
                    { (short)17, (byte)4, "Kamashi" },
                    { (short)18, (byte)4, "Metekel" },
                    { (short)19, (byte)5, "Gurage" },
                    { (short)20, (byte)5, "Hadiya" },
                    { (short)21, (byte)5, "Kembata Tembaro" },
                    { (short)22, (byte)5, "Silte" },
                    { (short)23, (byte)6, "Dire Dawa Urban" },
                    { (short)24, (byte)6, "Dire Dawa Rural" },
                    { (short)25, (byte)7, "Agnuak" },
                    { (short)26, (byte)7, "Majang" },
                    { (short)27, (byte)7, "Nuer" },
                    { (short)28, (byte)8, "Harar" },
                    { (short)29, (byte)8, "Harari Rural" },
                    { (short)30, (byte)9, "East Hararghe" },
                    { (short)31, (byte)9, "West Hararghe" },
                    { (short)32, (byte)9, "Arsi" },
                    { (short)33, (byte)9, "Bale" },
                    { (short)34, (byte)9, "East Shewa" },
                    { (short)35, (byte)9, "West Shewa" },
                    { (short)36, (byte)9, "North Shewa" },
                    { (short)37, (byte)9, "Jimma" },
                    { (short)38, (byte)9, "Illubabor" },
                    { (short)39, (byte)9, "East Wollega" },
                    { (short)40, (byte)9, "West Wollega" },
                    { (short)41, (byte)9, "Borena" },
                    { (short)42, (byte)9, "Guji" },
                    { (short)43, (byte)10, "Hawassa" },
                    { (short)44, (byte)10, "Sidama" },
                    { (short)45, (byte)11, "Sitti" },
                    { (short)46, (byte)11, "Fafan" },
                    { (short)47, (byte)11, "Jarar" },
                    { (short)48, (byte)11, "Nogob" },
                    { (short)49, (byte)11, "Shabelle" },
                    { (short)50, (byte)11, "Korahe" },
                    { (short)51, (byte)12, "Gamo" },
                    { (short)52, (byte)12, "Gofa" },
                    { (short)53, (byte)12, "Wolayita" },
                    { (short)54, (byte)12, "Konso" },
                    { (short)55, (byte)12, "South Omo" },
                    { (short)56, (byte)12, "Gedeo" },
                    { (short)57, (byte)13, "Kaffa" },
                    { (short)58, (byte)13, "Sheka" },
                    { (short)59, (byte)13, "Bench Sheko" },
                    { (short)60, (byte)13, "West Omo" },
                    { (short)61, (byte)13, "Dawro" },
                    { (short)62, (byte)14, "Central" },
                    { (short)63, (byte)14, "Eastern" },
                    { (short)64, (byte)14, "North Western" },
                    { (short)65, (byte)14, "Southern" },
                    { (short)66, (byte)14, "South Eastern" },
                    { (short)67, (byte)14, "Western" },
                    { (short)68, (byte)14, "Mekelle" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicantProfile_ZoneId",
                table: "ApplicantProfile",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_Application_IntakeId",
                table: "Application",
                column: "IntakeId");

            migrationBuilder.CreateIndex(
                name: "IX_Application_StatusId",
                table: "Application",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "UX_Application_Active",
                table: "Application",
                columns: new[] { "ApplicantId", "IntakeId" },
                unique: true,
                filter: "[StatusId] <> 6 AND [StatusId] <> 9");

            migrationBuilder.CreateIndex(
                name: "UX_Application_TrackingNumber",
                table: "Application",
                column: "TrackingNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationDocument_DocumentTypeId",
                table: "ApplicationDocument",
                column: "DocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationDocument_VerifiedBy",
                table: "ApplicationDocument",
                column: "VerifiedBy");

            migrationBuilder.CreateIndex(
                name: "UX_ApplicationDocument_Application_DocumentType",
                table: "ApplicationDocument",
                columns: new[] { "ApplicationId", "DocumentTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ApplicationStatus_StatusName",
                table: "ApplicationStatus",
                column: "StatusName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_ApplicationId",
                table: "ApplicationStatusHistory",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_ChangedBy",
                table: "ApplicationStatusHistory",
                column: "ChangedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_FromStatusId",
                table: "ApplicationStatusHistory",
                column: "FromStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationStatusHistory_ToStatusId",
                table: "ApplicationStatusHistory",
                column: "ToStatusId");

            migrationBuilder.CreateIndex(
                name: "UX_Department_DepartmentName",
                table: "Department",
                column: "DepartmentName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_DocumentType_DocumentName",
                table: "DocumentType",
                column: "DocumentName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Enrollment_ApplicationId",
                table: "Enrollment",
                column: "ApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Enrollment_StudentId",
                table: "Enrollment",
                column: "StudentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Intake_Program_AcademicYear",
                table: "Intake",
                columns: new[] { "ProgramId", "AcademicYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Notification_HistoryId",
                table: "Notification",
                column: "HistoryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Program_DepartmentId",
                table: "Program",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "UX_Program_ProgramName",
                table: "Program",
                column: "ProgramName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgramRequirement_DocumentTypeId",
                table: "ProgramRequirement",
                column: "DocumentTypeId");

            migrationBuilder.CreateIndex(
                name: "UX_Region_RegionName",
                table: "Region",
                column: "RegionName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Role_RoleName",
                table: "Role",
                column: "RoleName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StatusTransition_ToStatusId",
                table: "StatusTransition",
                column: "ToStatusId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_RoleId",
                table: "UserAccount",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UX_UserAccount_Email",
                table: "UserAccount",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_UserAccount_NationalId",
                table: "UserAccount",
                column: "NationalId",
                unique: true,
                filter: "[NationalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Zone_Region_ZoneName",
                table: "Zone",
                columns: new[] { "RegionId", "ZoneName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicantProfile");

            migrationBuilder.DropTable(
                name: "ApplicationDocument");

            migrationBuilder.DropTable(
                name: "Enrollment");

            migrationBuilder.DropTable(
                name: "Notification");

            migrationBuilder.DropTable(
                name: "ProgramRequirement");

            migrationBuilder.DropTable(
                name: "StatusTransition");

            migrationBuilder.DropTable(
                name: "Zone");

            migrationBuilder.DropTable(
                name: "ApplicationStatusHistory");

            migrationBuilder.DropTable(
                name: "DocumentType");

            migrationBuilder.DropTable(
                name: "Region");

            migrationBuilder.DropTable(
                name: "Application");

            migrationBuilder.DropTable(
                name: "ApplicationStatus");

            migrationBuilder.DropTable(
                name: "Intake");

            migrationBuilder.DropTable(
                name: "UserAccount");

            migrationBuilder.DropTable(
                name: "Program");

            migrationBuilder.DropTable(
                name: "Role");

            migrationBuilder.DropTable(
                name: "Department");
        }
    }
}
