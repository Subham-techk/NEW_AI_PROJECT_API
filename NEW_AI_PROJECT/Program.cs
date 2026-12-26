using Application_Layer;
using Application_Layer.Common;
using Infrastructure_Layer;
using Infrastructure_Layer.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using NEW_AI_PROJECT.Middleware;
using NEW_AI_PROJECT.Services;
using Persistence_Layer;
using Serilog;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

// ---- Layers -----------------------------------------------------------------
builder.Services.AddApplication();                          // business rules
builder.Services.AddPersistence(builder.Configuration);     // database and repositories
builder.Services.AddInfrastructure(builder.Configuration);  // Identity and JWT

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// ---- API --------------------------------------------------------------------
builder.Services.AddControllers(options =>
    {
        // A record with an empty or missing text field is valid; only [Required] makes a field required.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options =>
    {
        // The TMS_UI sends "" for an empty date and may send null for a cleared number box.
        options.JsonSerializerOptions.Converters.Add(new EmptyStringDateConverter());
        options.JsonSerializerOptions.Converters.Add(new AmountConverter());
        options.JsonSerializerOptions.Converters.Add(new WholeNumberConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // The UI shows "message" to the user as it is, so it carries the actual problems.
        options.InvalidModelStateResponseFactory = context =>
        {
            // When the JSON itself could not be read ("$.date" ...), only those errors matter:
            // the "body is required" error that comes with them is just a side effect.
            var entries = context.ModelState.Where(e => e.Value is { Errors.Count: > 0 }).ToList();
            if (entries.Any(e => e.Key.StartsWith('$')))
                entries = entries.Where(e => e.Key.StartsWith('$')).ToList();

            var errors = entries
                .SelectMany(e => e.Value!.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                .Distinct()
                .ToList();

            var message = errors.Count == 0 ? "Validation failed." : string.Join(" ", errors.Take(3));

            return new BadRequestObjectResult(ApiResponse.Fail(message, StatusCodes.Status400BadRequest, errors));
        };
    });

// Browser front ends (the Angular TMS_UI) allowed to call this API. Listed in "Cors:AllowedOrigins".
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

// ---- Authentication / authorization ------------------------------------------
var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep the short claim names from the token ("sub", "role", "tenant_id") as they are.
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            NameClaimType = AppClaims.Name,
            RoleClaimType = AppClaims.Role,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // 401 and 403 use the same response envelope as everything else.
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse.Fail("Login required or token expired.", StatusCodes.Status401Unauthorized));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse.Fail("You do not have permission for this action.", StatusCodes.Status403Forbidden));
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AppPolicies.TenantUser, policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(AppClaims.TenantId));

    options.AddPolicy(AppPolicies.TenantAdmin, policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(AppClaims.TenantId)
        .RequireRole(AppRoles.TenantAdmin));
});

// Slows down password guessing and sign-up spam: 10 auth calls per minute per client address.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
        await context.HttpContext.Response.WriteAsJsonAsync(
            ApiResponse.Fail("Too many requests. Try again in a minute.", StatusCodes.Status429TooManyRequests), ct);

    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

// ---- Swagger ----------------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();
