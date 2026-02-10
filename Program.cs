using System.Text;
using DotNetEnv;
using EhsMobileApi.Data;
using EhsMobileApi.Interfaces;
using EhsMobileApi.Middleware;
using EhsMobileApi.Repositories;
using EhsMobileApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithThreadId()
    .WriteTo.Console()
    .WriteTo.File(
        path: builder.Configuration["Serilog:File:Path"] ?? "logs/ehs-mobile-api-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30)
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EHS Mobile API",
        Version = "v1",
        Description = "EHS Mobile Gateway API"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "EHS Mobile API key header",
        Name = "EHS_MOBILE_API_KEY",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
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
            Array.Empty<string>()
        },
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                }
            },
            Array.Empty<string>()
        }
    });
});

var host = Environment.GetEnvironmentVariable("HOST")
           ?? throw new InvalidOperationException("HOST environment variable is required.");
var port = Environment.GetEnvironmentVariable("PORT")
           ?? throw new InvalidOperationException("PORT environment variable is required.");
var user = Environment.GetEnvironmentVariable("USER")
           ?? throw new InvalidOperationException("USER environment variable is required.");
var password = Environment.GetEnvironmentVariable("DB_PWD")
              ?? throw new InvalidOperationException("DB_PWD environment variable is required.");
var db = Environment.GetEnvironmentVariable("DATABASE")
         ?? throw new InvalidOperationException("DATABASE environment variable is required.");

var rawConnectionString = $"Server={host};Port={port};Database={db};User Id={user};Password={password};";

builder.Services.AddScoped<IDatabaseContext>(_ => new DatabaseContext(rawConnectionString));

var jwtSecretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
    ?? throw new InvalidOperationException("JWT_SECRET_KEY environment variable is required.");
var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER")
    ?? throw new InvalidOperationException("JWT_ISSUER environment variable is required.");
var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE")
    ?? throw new InvalidOperationException("JWT_AUDIENCE environment variable is required.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddCors(options =>
{
    var allowedOriginsEnv = Environment.GetEnvironmentVariable("ALLOWED_ORIGINS") ?? string.Empty;
    var allowedOrigins = allowedOriginsEnv
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    options.AddPolicy("AllowMobile", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins);
        }
        else
        {
            policy.AllowAnyOrigin();
        }

        policy.AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var ssoBaseUrl = Environment.GetEnvironmentVariable("SSO_API_BASE_URL")
                 ?? throw new InvalidOperationException("SSO_API_BASE_URL environment variable is required.");

builder.Services.AddHttpClient<ISsoAuthClient, SsoAuthClient>(client =>
{
    client.BaseAddress = new Uri(ssoBaseUrl);
});

builder.Services.AddScoped<IMobileRefreshTokenRepository, MobileRefreshTokenRepository>();
builder.Services.AddScoped<IMobileSessionRepository, MobileSessionRepository>();
builder.Services.AddScoped<IEhsMobileAuthService, EhsMobileAuthService>();

builder.Services.AddHostedService<MobileAutoLogoutService>();

var app = builder.Build();

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "EHS Mobile API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<ApiKeyMiddleware>();

app.UseCors("AllowMobile");

app.UseMiddleware<AuthenticationMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
