using System.Reflection;
using Microsoft.OpenApi.Models;

namespace OnlineSrs.Api.Infrastructure.Swagger;

public static class SwaggerExtensions
{
    /// <summary>Swagger/OpenAPI with XML comments and an "Authorize" button for the JWT bearer token.</summary>
    public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Online Student Registration System API",
                Version = "v1",
                Description = "Back end of the Online Student Registration System (Event-Driven Programming course project). " +
                              "Endpoints are grouped by user class: Applicant, Registrar Officer and Administrator."
            });

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }

            options.SchemaFilter<ExampleSchemaFilter>();

            const string schemeName = "Bearer";
            options.AddSecurityDefinition(schemeName, new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Paste the token returned by POST /api/auth/login. " +
                              "Enter only the token; Swagger adds the \"Bearer \" prefix.",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = schemeName
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }
}
