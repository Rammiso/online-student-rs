/*
  db-verify.sql: proves that the database itself refuses bad data (Deliverable 2, BR-01, BR-06, BR-07, BR-08).

  Run against a database created by the migration:
    sqlcmd -C -S localhost,1433 -U sa -P "$MSSQL_SA_PASSWORD" -d OnlineSrs -i docs/db-verify.sql
  (with the Docker container:  docker exec -i onlinesrs-sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -d OnlineSrs < docs/db-verify.sql)

  Everything runs in one transaction that is rolled back at the end, so nothing is left behind.
  Each case must fail. "PASS" means the database refused the row. "FAIL" means it accepted it.
  The last result set lists all cases. Cases 1-4 are the four required by the task, the rest cover other constraints.
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON; -- required by filtered indexes; sqlcmd turns it off by default
SET XACT_ABORT OFF; -- a refused row must not abort the whole script

-- A table variable, not a temp table: the ROLLBACK at the end must not erase the results.
DECLARE @Result TABLE (CaseNo int IDENTITY(1,1), Rule_ nvarchar(80), Attempt nvarchar(120), Outcome nvarchar(4), DatabaseMessage nvarchar(300));

BEGIN TRANSACTION;

-- Valid fixtures. Ids are read back with SCOPE_IDENTITY(), so no value depends on existing data.
DECLARE @dept smallint, @prog int, @intake int, @intakePast int, @user int, @user2 int, @app int, @hist int;

INSERT Department (DepartmentName) VALUES (N'verify-department');            SET @dept = SCOPE_IDENTITY();
INSERT [Program] (DepartmentId, ProgramName, DurationYears, MinGrade12Result) VALUES (@dept, N'verify-program', 4, 400);
SET @prog = SCOPE_IDENTITY();
INSERT Intake (ProgramId, AcademicYear, StartDate, ApplicationDeadline, Capacity) VALUES (@prog, N'2090/2091', '2090-09-01', '2090-08-01', 10);
SET @intake = SCOPE_IDENTITY();
INSERT UserAccount (RoleId, FullName, Email, NationalId, PasswordHash) VALUES (1, N'Verify One', N'verify1@example.test', N'VERIFY-NID-1', N'x');
SET @user = SCOPE_IDENTITY();
INSERT UserAccount (RoleId, FullName, Email, NationalId, PasswordHash) VALUES (1, N'Verify Two', N'verify2@example.test', N'VERIFY-NID-2', N'x');
SET @user2 = SCOPE_IDENTITY();
INSERT Application (TrackingNumber, ApplicantId, IntakeId) VALUES (N'APP-VERIFY-0001', @user, @intake);
SET @app = SCOPE_IDENTITY();
INSERT ApplicationStatusHistory (ApplicationId, FromStatusId, ToStatusId, ChangedBy, Note) VALUES (@app, NULL, 1, @user, NULL);
SET @hist = SCOPE_IDENTITY();

-- Each case: the statement must raise an error. Anything that succeeds is recorded as FAIL.
-- BR-01
BEGIN TRY
    INSERT Application (TrackingNumber, ApplicantId, IntakeId) VALUES (N'APP-VERIFY-0002', @user, @intake);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-01', N'second active application, same applicant and intake', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-01', N'second active application, same applicant and intake', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

-- BR-08
BEGIN TRY
    INSERT ApplicationStatusHistory (ApplicationId, FromStatusId, ToStatusId, ChangedBy, Note) VALUES (@app, 3, 6, @user, NULL);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-08', N'history row moving to Rejected with no note', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-08', N'history row moving to Rejected with no note', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

-- BR-06
BEGIN TRY
    INSERT UserAccount (RoleId, FullName, Email, NationalId, PasswordHash) VALUES (1, N'Verify Three', N'verify3@example.test', N'VERIFY-NID-1', N'x');
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-06', N'duplicate national ID', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-06', N'duplicate national ID', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

-- US-19
BEGIN TRY
    INSERT Intake (ProgramId, AcademicYear, StartDate, ApplicationDeadline, Capacity) VALUES (@prog, N'2091/2092', '2091-09-01', '2091-10-01', 10);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-19', N'application deadline after the start date', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-19', N'application deadline after the start date', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

-- Extra cases ------------------------------------------------------------------------------
BEGIN TRY
    INSERT ApplicationStatusHistory (ApplicationId, FromStatusId, ToStatusId, ChangedBy, Note) VALUES (@app, 3, 4, @user, N'   ');
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-08', N'history row moving to Returned for Correction with a blank note', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-08', N'history row moving to Returned for Correction with a blank note', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT UserAccount (RoleId, FullName, Email, PasswordHash) VALUES (1, N'Verify Four', N'VERIFY1@example.test', N'x');
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-06', N'duplicate email (different letter case)', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-06', N'duplicate email (different letter case)', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT Application (TrackingNumber, ApplicantId, IntakeId) VALUES (N'XYZ-VERIFY-0003', @user2, @intake);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-06', N'tracking number not starting with APP-', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-06', N'tracking number not starting with APP-', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT StatusTransition (FromStatusId, ToStatusId) VALUES (3, 3);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-07', N'status transition from a status to itself', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-07', N'status transition from a status to itself', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT ApplicationStatusHistory (ApplicationId, FromStatusId, ToStatusId, ChangedBy) VALUES (@app, 1, 99, @user);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-07', N'history row with a status that does not exist', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-07', N'history row with a status that does not exist', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT ApplicationDocument (ApplicationId, DocumentTypeId, OriginalFileName, StoredFilePath, FileExtension, FileSizeKb) VALUES (@app, 1, N'a.exe', N'p', N'exe', 10);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-06', N'document with extension exe', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-06', N'document with extension exe', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT ApplicationDocument (ApplicationId, DocumentTypeId, OriginalFileName, StoredFilePath, FileExtension, FileSizeKb) VALUES (@app, 1, N'a.pdf', N'p', N'pdf', 5121);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-06', N'document larger than 5120 KB', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-06', N'document larger than 5120 KB', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT ApplicationDocument (ApplicationId, DocumentTypeId, OriginalFileName, StoredFilePath, FileExtension, FileSizeKb) VALUES (@app, 1, N'a.pdf', N'p', N'pdf', 10);
    INSERT ApplicationDocument (ApplicationId, DocumentTypeId, OriginalFileName, StoredFilePath, FileExtension, FileSizeKb) VALUES (@app, 1, N'b.pdf', N'p2', N'pdf', 10);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-04', N'second file for the same document type', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-04', N'second file for the same document type', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT Intake (ProgramId, AcademicYear, StartDate, ApplicationDeadline, Capacity) VALUES (@prog, N'2092-2093', '2092-09-01', '2092-08-01', 10);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-19', N'academic year not in the form YYYY/YYYY', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-19', N'academic year not in the form YYYY/YYYY', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT Intake (ProgramId, AcademicYear, StartDate, ApplicationDeadline, Capacity) VALUES (@prog, N'2093/2094', '2093-09-01', '2093-08-01', 0);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-03', N'intake with capacity 0', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-03', N'intake with capacity 0', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT [Program] (DepartmentId, ProgramName, DurationYears, MinGrade12Result) VALUES (@dept, N'verify-program-2', 9, 400);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-18', N'program with duration 9 years', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-18', N'program with duration 9 years', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT ApplicantProfile (UserId, DateOfBirth, Gender, Phone, ZoneId, PreviousSchool, GraduationYear, Grade12Result)
    VALUES (@user, DATEADD(DAY, 1, CAST(SYSUTCDATETIME() AS date)), N'Male', N'1', 1, N's', 2020, 500);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-03', N'applicant born in the future', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-03', N'applicant born in the future', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT ApplicantProfile (UserId, DateOfBirth, Gender, Phone, ZoneId, PreviousSchool, GraduationYear, Grade12Result)
    VALUES (@user, '2005-01-01', N'Male', N'1', 1, N's', 2020, 701);
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-07', N'Grade 12 result above 700', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-07', N'Grade 12 result above 700', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT Notification (HistoryId, Message) VALUES (@hist, N'first');
    INSERT Notification (HistoryId, Message) VALUES (@hist, N'second');
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-11', N'two notifications for one history row', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-11', N'two notifications for one history row', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    -- A new history row, so that this case cannot fail because of the one-notification rule above.
    INSERT ApplicationStatusHistory (ApplicationId, FromStatusId, ToStatusId, ChangedBy) VALUES (@app, 1, 2, @user);
    INSERT Notification (HistoryId, Message, EmailStatus) VALUES (SCOPE_IDENTITY(), N'bad status', N'Queued');
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-11', N'notification with email status Queued', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'US-11', N'notification with email status Queued', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

BEGIN TRY
    INSERT Enrollment (ApplicationId, StudentId) VALUES (@app, N'VER/0001');
    INSERT Enrollment (ApplicationId, StudentId) VALUES (@app, N'VER/0002');
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-06', N'two enrollments for one application', N'FAIL', N'row was accepted');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'BR-06', N'two enrollments for one application', N'PASS', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

-- Positive controls: rows that must be ACCEPTED, so the cases above fail for the right reason.
-- Rejecting the first application frees the slot (Rejected is not active), and staff accounts may have no national ID.
BEGIN TRY
    UPDATE Application SET StatusId = 6 WHERE ApplicationId = @app;
    INSERT Application (TrackingNumber, ApplicantId, IntakeId) VALUES (N'APP-VERIFY-0004', @user, @intake);
    INSERT UserAccount (RoleId, FullName, Email, PasswordHash) VALUES (2, N'Staff A', N'staff-a@example.test', N'x');
    INSERT UserAccount (RoleId, FullName, Email, PasswordHash) VALUES (2, N'Staff B', N'staff-b@example.test', N'x');
    INSERT ApplicationStatusHistory (ApplicationId, FromStatusId, ToStatusId, ChangedBy, Note) VALUES (@app, 3, 6, @user, N'Grade 12 result is below the minimum.');
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'control', N'new application after rejection, two accounts without national ID, rejection with a note', N'PASS', N'accepted, as expected');
END TRY
BEGIN CATCH
    INSERT @Result (Rule_, Attempt, Outcome, DatabaseMessage) VALUES (N'control', N'new application after rejection, two accounts without national ID, rejection with a note', N'FAIL', LEFT(ERROR_MESSAGE(), 300));
END CATCH;

ROLLBACK TRANSACTION;

SELECT CaseNo, Rule_ AS [Rule], Attempt, Outcome, DatabaseMessage FROM @Result ORDER BY CaseNo;
SELECT SUM(CASE WHEN Outcome = 'PASS' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Outcome = 'FAIL' THEN 1 ELSE 0 END) AS Failed,
       (SELECT COUNT(*) FROM UserAccount WHERE Email LIKE N'verify%@example.test') AS LeftoverRows_ShouldBe0
FROM @Result;
