using System.Text.Json.Serialization;
using ERP.API.HealthChecks;
using ERP.API.Swagger;
using Microsoft.OpenApi.Models;

namespace ERP.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(
                    new JsonStringEnumConverter());
            });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FINORA API",
                Version = "v1"
            });

            // XML documentation comments (/// <summary>) of the API and Application (DTO) projects.
            foreach (var xmlFile in new[] { "ERP.API.xml", "ERP.Application.xml" })
            {
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                    options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }

            // "Authorize" button in Swagger UI: paste the access token returned by POST /api/v1/auth/login.
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "JWT access token. Paste only the token; the \"Bearer\" prefix is added automatically.",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header
            });

            // Shows the required permission and the 401/403 responses on every protected endpoint.
            options.OperationFilter<PermissionOperationFilter>();
        });

        return services;
    }

    public static IServiceCollection AddAppHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

        return services;
    }
}
