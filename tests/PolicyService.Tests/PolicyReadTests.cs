using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace PolicyService.Tests;

public sealed class PolicyReadTests(WebApplicationFactory<Program> application)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetPolicy_KnownNumber_ReturnsPolicy()
    {
        using var client = application.CreateClient();
        using var response = await client.GetAsync("/policies/POL-1001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var actual = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        using var expected = JsonDocument.Parse("""
            {
              "number": "POL-1001",
              "holderId": "c-ana",
              "type": "CAR",
              "validFrom": "2026-01-01",
              "validTo": "2026-12-31"
            }
            """);

        Assert.True(
            JsonElement.DeepEquals(expected.RootElement, actual.RootElement),
            $"Expected {expected.RootElement}, received {actual.RootElement}.");
    }

    [Fact]
    public async Task GetPolicy_UnknownNumber_ReturnsNotFound()
    {
        using var client = application.CreateClient();
        using var response = await client.GetAsync("/policies/POL-9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }
}
