using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Xunit;

namespace PolicyService.Tests;

public sealed class PolicyReadTests(PolicyTestApplication application)
    : IClassFixture<PolicyTestApplication>
{
    [Theory]
    [InlineData("/policies")]
    [InlineData("/policies/POL-1001")]
    public async Task GetPolicies_Anonymous_ReturnsUnauthorized(string path)
    {
        using var client = application.CreateClient();
        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/policies")]
    [InlineData("/policies/POL-1001")]
    public async Task GetPolicies_MalformedToken_ReturnsUnauthorized(string path)
    {
        using var client = application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "malformed-token");
        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetPolicies_NoUsableSubject_ReturnsUnauthorized(string? subject)
    {
        using var client = CreateCustomerClient(subject);
        using var list = await client.GetAsync("/policies");
        using var detail = await client.GetAsync("/policies/POL-1001");

        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, detail.StatusCode);
    }

    [Fact]
    public async Task GetPolicy_OwnNumber_ReturnsPolicy()
    {
        using var client = CreateCustomerClient("c-ana");
        using var response = await client.GetAsync("/policies/POL-1001");

        await AssertOkJsonAsync(response, """
            {
              "number": "POL-1001",
              "holderId": "c-ana",
              "type": "CAR",
              "validFrom": "2026-01-01",
              "validTo": "2026-12-31"
            }
            """);
    }

    [Theory]
    [InlineData("POL-1002")]
    [InlineData("POL-9999")]
    public async Task GetPolicy_ForeignOrUnknownNumber_ReturnsEmptyNotFound(string number)
    {
        using var client = CreateCustomerClient("c-ana");
        using var response = await client.GetAsync($"/policies/{number}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task GetPolicies_ReturnsOnlyOwnPoliciesSortedByNumber()
    {
        using var client = CreateCustomerClient("c-ana");
        using var response = await client.GetAsync("/policies");

        await AssertOkJsonAsync(response, """
            [
              {
                "number": "POL-1001",
                "holderId": "c-ana",
                "holderName": "Ana Test",
                "type": "CAR",
                "product": "Car comprehensive",
                "coverage": ["Glass breakage", "Collision"],
                "limit": 15000,
                "deductible": 150,
                "validFrom": "2026-01-01",
                "validTo": "2026-12-31"
              },
              {
                "number": "POL-1003",
                "holderId": "c-ana",
                "holderName": "Ana Test",
                "type": "TRAVEL",
                "product": "Travel insurance",
                "coverage": [],
                "limit": 3000,
                "deductible": 0,
                "validFrom": "2026-03-01",
                "validTo": "2027-02-28"
              }
            ]
            """);
    }

    [Fact]
    public async Task GetPolicies_CustomerWithoutPolicies_ReturnsEmptyArray()
    {
        using var client = CreateCustomerClient("c-brez-polic");
        using var response = await client.GetAsync("/policies");

        await AssertOkJsonAsync(response, "[]");
    }

    private HttpClient CreateCustomerClient(string? subject)
    {
        var client = application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", application.CreateAccessToken(subject));
        return client;
    }

    private static async Task AssertOkJsonAsync(HttpResponseMessage response, string expectedJson)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var actual = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        using var expected = JsonDocument.Parse(expectedJson);
        Assert.True(
            JsonElement.DeepEquals(expected.RootElement, actual.RootElement),
            $"Expected {expected.RootElement}, received {actual.RootElement}.");
    }
}
