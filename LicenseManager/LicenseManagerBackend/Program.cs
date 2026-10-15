using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Application.Services;
using LicenseManagerBackend.Application.Configuration;
using LicenseManagerBackend.Infrastructure.Data;
using LicenseManagerBackend.Infrastructure.Repositories;
using LicenseManagerBackend.Infrastructure.Services;
using LicenseManagerBackend.Infrastructure.Cryptography;
using LicenseManagerBackend.Infrastructure.FileHandling;
using LicenseManagerBackend.Infrastructure.Hubs;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Serilog;
using LicenseManagerBackend.Infrastructure.Middlewares;
using Microsoft.OpenApi.Models;
using System.Reflection;
using System.IO;
using System.Text.Json.Serialization;
using System;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Production.local.json", optional: true, reloadOnChange: false);

// Configure Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration));

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options => 
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.Converters.Add(new LicenseManagerBackend.Application.Configuration.StringTrimmingConverter());
        options.JsonSerializerOptions.Converters.Add(new LicenseManagerBackend.Application.Configuration.UtcDateTimeConverter());
        options.JsonSerializerOptions.Converters.Add(new LicenseManagerBackend.Application.Configuration.NullableUtcDateTimeConverter());
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        var builtInFactory = options.InvalidModelStateResponseFactory;
        options.InvalidModelStateResponseFactory = context =>
        {
            var unmappedFieldErrors = new System.Collections.Generic.List<object>();
            
            foreach (var keyModelStatePair in context.ModelState)
            {
                var key = keyModelStatePair.Key;
                var errors = keyModelStatePair.Value.Errors;
                
                foreach (var error in errors)
                {
                    if ((error.Exception is System.Text.Json.JsonException jsonEx && jsonEx.Message.Contains("could not be mapped", StringComparison.OrdinalIgnoreCase)) ||
                        error.ErrorMessage.Contains("could not be mapped", StringComparison.OrdinalIgnoreCase))
                    {
                        var fieldName = key;
                        var message = error.Exception?.Message ?? error.ErrorMessage;
                        
                        var startIndex = message.IndexOf('\'');
                        var endIndex = message.IndexOf('\'', startIndex + 1);
                        if (startIndex >= 0 && endIndex > startIndex)
                        {
                            fieldName = message.Substring(startIndex + 1, endIndex - startIndex - 1);
                        }
                        
                        unmappedFieldErrors.Add(new { field = fieldName, message = "Unknown property." });
                    }
                }
            }

            if (unmappedFieldErrors.Count > 0)
            {
                return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
                {
                    code = "UNKNOWN_FIELD",
                    message = "The request contains unknown properties.",
                    errors = unmappedFieldErrors
                });
            }

            return builtInFactory(context);
        };
    });

builder.Services.AddHttpContextAccessor();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "License Manager API", Version = "v1" });

    // JWT Authentication
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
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
            new string[] {}
        }
    });

    // Include XML comments
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });
});

// Configure Entity Framework Core with SQL Server
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure Dependency Injection
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IPermissionRepository, PermissionRepository>();
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IClientSerialNumberRepository, ClientSerialNumberRepository>();
builder.Services.AddScoped<ILicenseRequestRepository, LicenseRequestRepository>();
builder.Services.AddScoped<ILicenseRepository, LicenseRepository>();
builder.Services.AddScoped<IContractTemplateRepository, ContractTemplateRepository>();

// Register Cryptography services
builder.Services.AddScoped<IRsaCryptoService, RsaCryptoService>();
builder.Services.AddScoped<IAesCryptoService, AesCryptoService>();
builder.Services.AddScoped<IFingerprintService, FingerprintService>();

// Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IClientSerialNumberService, ClientSerialNumberService>();
builder.Services.AddScoped<ILicenseRequestService, LicenseRequestService>();
builder.Services.AddScoped<ILicenseService, LicenseService>();
builder.Services.AddScoped<ILicenseGenerationService, LicenseGenerationService>();
builder.Services.AddScoped<IContractValidationService, ContractValidationService>();
builder.Services.AddScoped<IContractTemplateService, ContractTemplateService>();
builder.Services.AddScoped<IPermissionAuthorizationService, PermissionAuthorizationService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

// Register Background Services
builder.Services.AddSingleton<LicenseManagerBackend.Application.BackgroundServices.TokenRevocationChannel>();
builder.Services.AddHostedService<LicenseManagerBackend.Application.BackgroundServices.TokenRevocationBackgroundService>();
builder.Services.AddHostedService<LicenseManagerBackend.Application.BackgroundServices.ExpiredTokensCleanupService>();

// Register File Handlers and Services
builder.Services.AddScoped<IReqFileReader, ReqFileReader>();
builder.Services.AddScoped<IReqFileWriter, ReqFileWriter>();
builder.Services.AddScoped<ILicFileReader, LicFileReader>();
builder.Services.AddScoped<ILicFileWriter, LicFileWriter>();

var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(secretKey!))
    };
    // Allow SignalR to receive the JWT token via query string (required for WebSocket transport)
    options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return System.Threading.Tasks.Task.CompletedTask;
        }
    };
});

// Add Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("LimitPolicy", policy =>
    {
        policy.PermitLimit = 5;
        policy.Window = TimeSpan.FromMinutes(1);
        policy.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("ClientRequestPolicy", policy =>
    {
        policy.PermitLimit = 3;
        policy.Window = TimeSpan.FromMinutes(1);
        policy.QueueLimit = 0;
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/json";

        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            success = false,
            message = "Too many attempts. Please try again in a minute.",
            errorCode = "RATE_LIMIT_EXCEEDED"
        }, cancellationToken);
    };
});

builder.Services.AddScoped<IRoleService, RoleService>();

builder.Services.Configure<FrontendSettings>(builder.Configuration.GetSection("FrontendSettings"));
builder.Services.Configure<AuthCookieSettings>(builder.Configuration.GetSection("AuthCookie"));
builder.Services.AddHealthChecks();
builder.Services.AddHostedService<LicenseExpirationService>();
builder.Services.AddScoped<IMailService, SmtpMailService>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<INotificationService, NotificationService>();


builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 10 * 1024 * 1024;
});

var app = builder.Build();

// Seed Database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<AppDbContext>();
    await DatabaseSeeder.SeedAsync(context);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("FrontendCors");

// Add Global Exception Handling
app.UseMiddleware<GlobalExceptionMiddleware>();

// Add Request/Response Logging Middleware
app.UseMiddleware<RequestResponseLoggingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

// Add Rate Limiting Middleware
app.UseRateLimiter();

app.MapControllers();
app.MapHub<LicenseManagerHub>("/hubs/licensemanager");

app.MapHealthChecks("/health");

app.MapGet("/api/ping", (IConfiguration config, IWebHostEnvironment env) => Results.Ok(new
{
    service = "LicenseManagerBackend",
    status = "Running",
    environment = env.EnvironmentName,
    machine = Environment.MachineName,
    frontendBaseUrl = config["FrontendSettings:BaseUrl"],
    utc = DateTime.UtcNow
}));

app.Run();

