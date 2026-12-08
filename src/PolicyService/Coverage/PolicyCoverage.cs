using PolicyService.Persistence;

namespace PolicyService.Coverage;

internal static class PolicyCoverage
{
    public static PolicyCoverageResponse Evaluate(Policy policy, DateOnly incidentDate, string coverageCode)
    {
        if (incidentDate < policy.ValidFrom)
        {
            return Result(false, false, "POLICY_NOT_YET_VALID");
        }

        if (incidentDate > policy.ValidTo)
        {
            return Result(false, false, "POLICY_EXPIRED");
        }

        if (policy.ExcludedCodes.Contains(coverageCode, StringComparer.OrdinalIgnoreCase))
        {
            return Result(true, false, "COVERAGE_EXCLUDED");
        }

        if (policy.CoveredCodes.Contains(coverageCode, StringComparer.OrdinalIgnoreCase))
        {
            return Result(true, true, "COVERED");
        }

        var noCoverageRules = policy.CoveredCodes.Length == 0 && policy.ExcludedCodes.Length == 0;
        return Result(true, false, noCoverageRules ? "COVERAGE_NOT_CONFIGURED" : "COVERAGE_NOT_INCLUDED");

        PolicyCoverageResponse Result(bool policyValid, bool covered, string reason) =>
            new(policy.Number, incidentDate, coverageCode, policyValid, covered, reason);
    }
}

internal sealed record PolicyCoverageRequest(DateOnly? IncidentDate, string? CoverageCode);

internal sealed record PolicyCoverageResponse(
    string Number,
    DateOnly IncidentDate,
    string CoverageCode,
    bool PolicyValid,
    bool Covered,
    string Reason);
