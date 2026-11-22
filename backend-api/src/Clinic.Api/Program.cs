using System.Threading.RateLimiting;
using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Security;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Api.Security;
using Clinic.Infrastructure;
using Clinic.Infrastructure.Repositories.Sync.Core.Push;
using Clinic.Infrastructure.Security.Audit;
using Clinic.Sync;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

const long MaxRequestBodyBytes = 16 * 1024 * 1024;
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = MaxRequestBodyBytes;
});

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();

builder.Services.AddApplicationSecurity(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

// Enrich audit rows with client IP without coupling Application to ASP.NET.
builder.Services.AddScoped<IAuthAuditService>(sp =>
    new HttpContextAuthAuditDecorator(
        sp.GetRequiredService<EfAuthAuditService>(),
        sp.GetRequiredService<IHttpContextAccessor>()));

builder.Services.AddSyncInfrastructure(CorePushRepositoryAssembly.Value);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearerOptions, jwtAccessor) =>
    {
        JwtOptions jwtOptions = jwtAccessor.Value;
        bearerOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
            IssuerSigningKeyResolver = (token, securityToken, _, _) =>
                CoreJwtKeyDeriver.ResolveIssuerSigningKeys(token, securityToken, jwtOptions.Secret),
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCors();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // Native mobile clients do not need CORS; keep open only for local tooling.
    app.UseCors(policy => policy
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod());
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
