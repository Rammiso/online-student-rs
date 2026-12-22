using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using OnlineSrs.Api.Dtos;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace OnlineSrs.Api.Infrastructure.Swagger;

/// <summary>Example payloads for the request bodies, so "Try it out" starts with valid data.</summary>
public sealed class ExampleSchemaFilter : ISchemaFilter
{
    private static OpenApiString S(string v) => new(v);
    private static OpenApiInteger I(int v) => new(v);
    private static OpenApiDouble D(double v) => new(v);

    private static readonly Dictionary<Type, IOpenApiAny> Examples = new()
    {
        [typeof(RegisterRequest)] = new OpenApiObject
        {
            ["fullName"] = S("Abebe Kebede"), ["email"] = S("abebe@example.com"), ["nationalId"] = S("ID-123456"), ["password"] = S("Str0ng-Pass")
        },
        [typeof(LoginRequest)] = new OpenApiObject { ["email"] = S("abebe@example.com"), ["password"] = S("Str0ng-Pass") },
        [typeof(CreateRegistrarRequest)] = new OpenApiObject
        {
            ["fullName"] = S("Hana Tesfaye"), ["email"] = S("hana@srs.local"), ["password"] = S("Reg1strar!")
        },
        [typeof(DepartmentRequest)] = new OpenApiObject { ["departmentName"] = S("Computing and Informatics") },
        [typeof(ProgramRequest)] = new OpenApiObject
        {
            ["departmentId"] = I(1), ["programName"] = S("BSc Software Engineering"), ["durationYears"] = I(4), ["minGrade12Result"] = D(450)
        },
        [typeof(ProgramRequirementsRequest)] = new OpenApiObject { ["documentTypeIds"] = new OpenApiArray { I(1), I(3), I(4) } },
        [typeof(IntakeCreateRequest)] = new OpenApiObject
        {
            ["programId"] = I(1), ["academicYear"] = S("2027/2028"), ["startDate"] = S("2027-09-01"),
            ["applicationDeadline"] = S("2027-08-01"), ["capacity"] = I(30)
        },
        [typeof(IntakeUpdateRequest)] = new OpenApiObject
        {
            ["academicYear"] = S("2027/2028"), ["startDate"] = S("2027-09-01"), ["applicationDeadline"] = S("2027-08-01"), ["capacity"] = I(40)
        },
        [typeof(ProfileRequest)] = new OpenApiObject
        {
            ["dateOfBirth"] = S("2007-03-14"), ["gender"] = S("Female"), ["phone"] = S("+251911000000"), ["zoneId"] = I(1),
            ["previousSchool"] = S("Bole Preparatory School"), ["graduationYear"] = I(2025), ["grade12Result"] = D(540.5)
        },
        [typeof(StartApplicationRequest)] = new OpenApiObject { ["intakeId"] = I(1) },
        [typeof(VerifyDocumentRequest)] = new OpenApiObject { ["status"] = S("Not Valid"), ["note"] = S("The photo is blurry.") },
        [typeof(ReturnRequest)] = new OpenApiObject { ["note"] = S("Please upload a clearer copy of your ID.") },
        [typeof(RejectRequest)] = new OpenApiObject { ["reason"] = S("The Grade 12 certificate could not be confirmed.") }
    };

    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (Examples.TryGetValue(context.Type, out var example))
        {
            schema.Example = example;
        }
    }
}
