namespace PolicyService.Persistence;

internal sealed class Policy
{
    public required string Number { get; init; }
    public required string HolderId { get; init; }
    public required string HolderName { get; init; }
    public required string Type { get; init; }
    public required string Product { get; init; }
    public string[] Coverage { get; init; } = [];
    public string[] CoveredCodes { get; init; } = [];
    public string[] ExcludedCodes { get; init; } = [];
    public decimal Limit { get; init; }
    public decimal Deductible { get; init; }
    public DateOnly ValidFrom { get; init; }
    public DateOnly ValidTo { get; init; }
}
