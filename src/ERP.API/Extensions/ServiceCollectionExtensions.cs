using System.Text.Json.Serialization;
using System.IO;
using ERP.API.HealthChecks;
using ERP.API.Hubs;
using ERP.Application.Abstractions.Notifications;
using Microsoft.OpenApi.Models;

namespace ERP.API.Extensions;

/// <summary>Registration helpers for API presentation and infrastructure services.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers API controllers, JSON conventions, SignalR, and OpenAPI generation.</summary>
    /// <param name="services">Application service collection.</param>
    /// <returns>The service collection for further registration.</returns>
    public static IServiceCollection AddApiServices(
        this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddScoped<IUserNotificationPublisher, SignalRNotificationPublisher>();

        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(
                    new JsonStringEnumConverter());
            });
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            foreach (var xmlFile in new[] { "ERP.API.xml", "ERP.Application.xml" })
            {
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

                if (File.Exists(xmlPath))
                    options.IncludeXmlComments(xmlPath);
            }
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FINORA API",
                Version = "v1"
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Enter JWT Bearer token as: Bearer {token}",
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
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }

    /// <summary>Registers the database readiness health check.</summary>
    /// <param name="services">Application service collection.</param>
    /// <returns>The service collection for further registration.</returns>
    public static IServiceCollection AddAppHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

        return services;
    }

    
}
