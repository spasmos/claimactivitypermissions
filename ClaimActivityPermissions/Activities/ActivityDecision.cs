namespace ClaimActivityPermissions;

internal enum ActivityDecisionStatus
{
    Pass,
    Allow
}

internal readonly record struct ActivityDecision(
    ActivityDecisionStatus Status,
    string ActivityCode,
    string TargetCode,
    bool IsPlacement = false)
{
    public bool IsAllowed => Status == ActivityDecisionStatus.Allow;

    public static ActivityDecision Pass { get; } = new(ActivityDecisionStatus.Pass, string.Empty, string.Empty);

    public static ActivityDecision Allow(string activityCode, string targetCode, bool isPlacement = false)
    {
        return new ActivityDecision(ActivityDecisionStatus.Allow, activityCode, targetCode, isPlacement);
    }
}
