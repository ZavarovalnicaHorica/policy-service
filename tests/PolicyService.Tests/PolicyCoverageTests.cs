using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace PolicyService.Tests;

public sealed class PolicyCoverageTests(PolicyTestApplication application)
    : IClassFixture<PolicyTestApplication>
{
    [Theory]
    [InlineData("2025-12-31", false, "POLICY_NOT_YET_VALID")]
    [InlineData("2026-01-01", true, "COVERED")]
    [InlineData("2026-12-31", true, "COVERED")]
    [InlineData("2027-01-01", false, "POLICY_EXPIRED")]
    public async Task CheckCoverage_UsesInclusivePolicyDates(string incidentDate, bool policyValid, string reason)
    {
        using var client = CreateCustomerClient();
        using var response = await client.PostAsJsonAsync("/policies/POL-1001/coverage-check", new
        {
            incidentDate,
            coverageCode = "  collision  "
        });

        await AssertDecisionAsync(response, "POL-1001", incidentDate, "COLLISION", policyValid, policyValid, reason);
    }

    [Theory]
    [InlineData("POL-1001", "GLASS_BREAKAGE", "COVERAGE_EXCLUDED")]
    [InlineData("POL-1001", "RACING_DAMAGE", "COVERAGE_EXCLUDED")]
    [InlineData("POL-1001", "VANDALISM", "COVERAGE_NOT_INCLUDED")]
    [InlineData("POL-1003", "COLLISION", "COVERAGE_NOT_CONFIGURED")]
    public async Task CheckCoverage_ExplainsWhyValidPolicyDoesNotCover(string number, string coverageCode, string reason)
    {
        const string incidentDate = "2026-06-15";
        using var client = CreateCustomerClient();
        using var response = await client.PostAsJsonAsync($"/policies/{number}/coverage-check", new
        {
            incidentDate,
            coverageCode
        });

        await AssertDecisionAsync(response, number, incidentDate, coverageCode, policyValid: true, covered: false, reason: reason);
    }

    [Fact]
    public async Task CheckCoverage_Anonymous_ReturnsUnauthorized()
    {
        using var client = application.CreateClient();
        using var response = await client.PostAsJsonAsync("/policies/POL-1001/coverage-check", new
        {
            incidentDate = "2026-06-15",
            coverageCode = "COLLISION"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("POL-1002")]
    [InlineData("POL-9999")]
    public async Task CheckCoverage_ForeignOrUnknownNumber_ReturnsEmptyNotFound(string number)
    {
        using var client = CreateCustomerClient();
        using var response = await client.PostAsJsonAsync($"/policies/{number}/coverage-check", new
        {
            incidentDate = "2026-06-15",
            coverageCode = "WATER_DAMAGE"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("""{"coverageCode":"COLLISION"}""")]
    [InlineData("""{"incidentDate":"","coverageCode":"COLLISION"}""")]
    [InlineData("""{"incidentDate":" ","coverageCode":"COLLISION"}""")]
    [InlineData("""{"incidentDate":"2026-02-30","coverageCode":"COLLISION"}""")]
    [InlineData("""{"incidentDate":"2026-06-15"}""")]
    [InlineData("""{"incidentDate":"2026-06-15","coverageCode":""}""")]
    [InlineData("""{"incidentDate":"2026-06-15","coverageCode":"  "}""")]
    public async Task CheckCoverage_InvalidInput_ReturnsBadRequest(string json)
    {
        using var client = CreateCustomerClient();
        using var body = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/policies/POL-1001/coverage-check", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private HttpClient CreateCustomerClient()
    {
        var client = application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", application.CreateAccessToken("c-ana"));
        return client;
    }

    private static async Task AssertDecisionAsync(
        HttpResponseMessage response,
        string number,
        string incidentDate,
        string coverageCode,
        bool policyValid,
        bool covered,
        string reason)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var actual = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var expected = JsonSerializer.SerializeToElement(new { number, incidentDate, coverageCode, policyValid, covered, reason });
        Assert.True(JsonElement.DeepEquals(expected, actual.RootElement), $"Expected {expected}, received {actual.RootElement}.");
    }
}
