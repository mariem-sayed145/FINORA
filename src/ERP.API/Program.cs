using ERP.API.Extensions;
using ERP.Application;
using ERP.Infrastructure;
using ERP.Infrastructure.Persistence.Context;
using ERP.Infrastructure.Persistence.Seeding;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ERP.API.BackgroundWorkers;

var builder = WebApplication.CreateBuilder(args);

// Register Clean Architecture layers
builder.Services.AddApiServices();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<AiJobWorker>();

builder.Services.AddAppHealthChecks();

var jwtSettings = builder.Configuration.GetSection("Jwt");
var key = Encoding.UTF8.GetBytes(jwtSettings["Key"]!);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

builder.Services.AddAuthorization(options =>
{
    // Identity - Users
    options.AddPolicy("Identity.Users.Read", p => p.RequireClaim("permission", "Identity.Users.Read"));
    options.AddPolicy("Identity.Users.Create", p => p.RequireClaim("permission", "Identity.Users.Create"));
    options.AddPolicy("Identity.Users.Update", p => p.RequireClaim("permission", "Identity.Users.Update"));
    options.AddPolicy("Identity.Users.Deactivate", p => p.RequireClaim("permission", "Identity.Users.Deactivate"));

    // Identity - Roles
    options.AddPolicy("Identity.Roles.Read", p => p.RequireClaim("permission", "Identity.Roles.Read"));
    options.AddPolicy("Identity.Roles.Manage", p => p.RequireClaim("permission", "Identity.Roles.Manage"));

    // Identity - Permissions
    options.AddPolicy("Identity.Permissions.Read", p => p.RequireClaim("permission", "Identity.Permissions.Read"));
    options.AddPolicy("Identity.Permissions.Assign", p => p.RequireClaim("permission", "Identity.Permissions.Assign"));

    options.AddPolicy("Organization.Departments.Read", p => p.RequireClaim("permission", "Organization.Departments.Read"));
    options.AddPolicy("Organization.Departments.Create", p => p.RequireClaim("permission", "Organization.Departments.Create"));
    options.AddPolicy("Organization.Departments.Update", p => p.RequireClaim("permission", "Organization.Departments.Update"));
    options.AddPolicy("Organization.Employees.Read", p => p.RequireClaim("permission", "Organization.Employees.Read"));
    options.AddPolicy("Organization.Employees.Create", p => p.RequireClaim("permission", "Organization.Employees.Create"));
    options.AddPolicy("Organization.Employees.Update", p => p.RequireClaim("permission", "Organization.Employees.Update"));
    options.AddPolicy("Organization.Employees.Activate", p => p.RequireClaim("permission", "Organization.Employees.Activate"));
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<FinoraDbContext>();
    var databaseSeeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await databaseSeeder.SeedAsync(dbContext);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options =>
    {
        options.RouteTemplate = "openapi/{documentName}.json";
    });

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "FINORA API v1");
    });
}

app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapAppHealthChecks();

app.MapControllers();

await app.RunAsync();
