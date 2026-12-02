var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var samplePolicy = new PolicyReadResponse(
    Number: "POL-1001",
    HolderId: "c-ana",
    Type: "CAR",
    ValidFrom: new DateOnly(2026, 1, 1),
    ValidTo: new DateOnly(2026, 12, 31));

app.MapGet("/", () => "Hello World!");

app.MapGet("/policies/{number}", (string number) =>
    number == samplePolicy.Number ? Results.Ok(samplePolicy) : Results.NotFound());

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
