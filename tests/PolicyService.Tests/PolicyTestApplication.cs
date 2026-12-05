using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using PolicyService.Persistence;

namespace PolicyService.Tests;

public sealed class PolicyTestApplication : WebApplicationFactory<Program>
{
    private const string Issuer = "https://policy-tests.example.invalid";
    private readonly string databaseName = $"policy-tests-{Guid.NewGuid():N}";
    private readonly RsaSecurityKey signingKey = CreateSigningKey();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<PolicyDbContext>>();
            services.AddDbContext<PolicyDbContext>(options => options.UseInMemoryDatabase(databaseName));

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                configuration.SigningKeys.Add(signingKey);
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
                options.TokenValidationParameters.ValidIssuer = Issuer;
            });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PolicyDbContext>();
        db.Policies.AddRange(
            new Policy
            {
                Number = "POL-1003",
                HolderId = "c-ana",
                HolderName = "Ana Test",
                Type = "TRAVEL",
                Product = "Travel insurance",
                Limit = 3000m,
                Deductible = 0m,
                ValidFrom = new DateOnly(2026, 3, 1),
                ValidTo = new DateOnly(2027, 2, 28)
            },
            new Policy
            {
                Number = "POL-1002",
                HolderId = "c-boris",
                HolderName = "Boris Test",
                Type = "HOME",
                Product = "Home insurance",
                Coverage = ["Water damage"],
                CoveredCodes = ["WATER_DAMAGE"],
                Limit = 50000m,
                Deductible = 200m,
                ValidFrom = new DateOnly(2026, 1, 1),
                ValidTo = new DateOnly(2026, 12, 31)
            },
            new Policy
            {
                Number = "POL-1001",
                HolderId = "c-ana",
                HolderName = "Ana Test",
                Type = "CAR",
                Product = "Car comprehensive",
                Coverage = ["Glass breakage", "Collision"],
                CoveredCodes = ["COLLISION", "GLASS_BREAKAGE"],
                ExcludedCodes = ["GLASS_BREAKAGE", "RACING_DAMAGE"],
                Limit = 15000m,
                Deductible = 150m,
                ValidFrom = new DateOnly(2026, 1, 1),
                ValidTo = new DateOnly(2026, 12, 31)
            });
        db.SaveChanges();

        return host;
    }

    internal string CreateAccessToken(string? subject)
    {
        var claims = subject is null ? Array.Empty<Claim>() : new[] { new Claim(JwtRegisteredClaimNames.Sub, subject) };
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: Issuer,
            claims: claims,
            notBefore: now.AddMinutes(-1),
            expires: now.AddMinutes(5),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static RsaSecurityKey CreateSigningKey()
    {
        using var rsa = RSA.Create(2048);
        return new RsaSecurityKey(rsa.ExportParameters(includePrivateParameters: true))
        {
            KeyId = "policy-local-test"
        };
    }
}
