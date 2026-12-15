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
    // Default: HTTPS outside Development. Inside a cluster auth-service is reached over plain HTTP, so it can be turned off.
    options.RequireHttpsMetadata = auth.GetValue("RequireHttpsMetadata", !builder.Environment.IsDevelopment());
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

// Database:Migrate=true applies the EF Core migrations at startup (local Docker Compose).
// Without it the migrations are a separate deployment step (dotnet ef database update).
if (app.Configuration.GetValue("Database:Migrate", false))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<PolicyDbContext>().Database.MigrateAsync();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Hello World!");

var policies = app.MapGroup("/policies").RequireAuthorization();

policies.MapGet("", async (ClaimsPrincipal user, PolicyDbContext db, CancellationToken cancellationToken, string? holderId) =>
{
    // Customers see their own policies. Employees and AgentService see every policy, or one holder's with ?holderId=.
    var query = db.Policies.AsQueryable();
    if (!StaffAccess.IsStaff(user))
    {
        var ownId = user.FindFirstValue("sub");
        query = query.Where(policy => policy.HolderId == ownId);
    }
    else if (!string.IsNullOrWhiteSpace(holderId))
    {
        query = query.Where(policy => policy.HolderId == holderId);
    }

    var ownPolicies = await query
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
    var isStaff = StaffAccess.IsStaff(user);
    var policy = await db.Policies
        .Where(policy => policy.Number == number && (isStaff || policy.HolderId == holderId))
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
    var isStaff = StaffAccess.IsStaff(user);
    var policy = await db.Policies.AsNoTracking().SingleOrDefaultAsync(
        policy => policy.Number == number && (isStaff || policy.HolderId == holderId),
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

/// <summary>Employees (and AgentService, which signs in with the AGENT role) may read every policy.</summary>
internal static class StaffAccess
{
    private static readonly HashSet<string> StaffRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "AGENT", "REVIEWER", "ADMIN", "EMPLOYEE", "MANAGER"
    };

    // MapInboundClaims is off, so auth-service's "roles" array arrives as one "roles" claim per role.
    public static bool IsStaff(ClaimsPrincipal user) =>
        user.FindAll("roles").Concat(user.FindAll("role")).Any(claim => StaffRoles.Contains(claim.Value));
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
