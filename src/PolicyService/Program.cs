using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PolicyService.Coverage;
using PolicyService.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<PolicyDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("PolicyDb")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:PolicyDb to access PostgreSQL.");

    options.UseNpgsql(connectionString);
});

var auth = builder.Configuration.GetSection("Auth");
var audience = auth["Audience"];
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = auth["Authority"];
    options.Audience = audience;
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment() || auth.GetValue("RequireHttpsMetadata", true);
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        ValidateAudience = !string.IsNullOrWhiteSpace(audience),
        ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
        ClockSkew = TimeSpan.FromSeconds(30)
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = context =>
        {
            if (string.IsNullOrWhiteSpace(context.Principal?.FindFirstValue("sub")))
            {
                context.Fail("The token must contain a subject.");
            }

            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Hello World!");

var policies = app.MapGroup("/policies").RequireAuthorization();

policies.MapGet("", async (ClaimsPrincipal user, PolicyDbContext db, CancellationToken cancellationToken) =>
{
    var holderId = user.FindFirstValue("sub");
    var ownPolicies = await db.Policies
        .Where(policy => policy.HolderId == holderId)
        .OrderBy(policy => policy.Number)
        .Select(policy => new PolicyListItem(
            policy.Number,
            policy.HolderId,
            policy.HolderName,
            policy.Type,
            policy.Product,
            policy.Coverage,
            policy.Limit,
            policy.Deductible,
            policy.ValidFrom,
            policy.ValidTo))
        .ToListAsync(cancellationToken);

    return Results.Ok(ownPolicies);
});

policies.MapGet("/{number}", async (string number, ClaimsPrincipal user, PolicyDbContext db, CancellationToken cancellationToken) =>
{
    var holderId = user.FindFirstValue("sub");
    var policy = await db.Policies
        .Where(policy => policy.Number == number && policy.HolderId == holderId)
        .Select(policy => new PolicyReadResponse(
            policy.Number,
            policy.HolderId,
            policy.Type,
            policy.ValidFrom,
            policy.ValidTo))
        .SingleOrDefaultAsync(cancellationToken);

    return policy is null ? Results.NotFound() : Results.Ok(policy);
});

policies.MapPost("/{number}/coverage-check", async (
    string number,
    PolicyCoverageRequest request,
    ClaimsPrincipal user,
    PolicyDbContext db,
    CancellationToken cancellationToken) =>
{
    if (request.IncidentDate is not { } incidentDate || string.IsNullOrWhiteSpace(request.CoverageCode))
    {
        return Results.Problem("Provide incidentDate and coverageCode.", statusCode: StatusCodes.Status400BadRequest);
    }

    var holderId = user.FindFirstValue("sub");
    var policy = await db.Policies.AsNoTracking().SingleOrDefaultAsync(
        policy => policy.Number == number && policy.HolderId == holderId,
        cancellationToken);

    if (policy is null)
    {
        return Results.NotFound();
    }

    var coverageCode = request.CoverageCode.Trim().ToUpperInvariant();
    return Results.Ok(PolicyCoverage.Evaluate(policy, incidentDate, coverageCode));
});

app.Run();

public partial class Program
{
}

internal sealed record PolicyReadResponse(
    string Number,
    string HolderId,
    string Type,
    DateOnly ValidFrom,
    DateOnly ValidTo);

internal sealed record PolicyListItem(
    string Number,
    string HolderId,
    string HolderName,
    string Type,
    string Product,
    string[] Coverage,
    decimal Limit,
    decimal Deductible,
    DateOnly ValidFrom,
    DateOnly ValidTo);
