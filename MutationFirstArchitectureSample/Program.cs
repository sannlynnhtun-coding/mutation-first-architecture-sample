var initialState = new FeatureFlagsState(new Dictionary<string, bool>
{
    ["new-checkout"] = false
});

var engine = new MutationEngine(new RequireApprovalPolicy());

var denied = engine.Execute(
    new EnableFeatureMutation("new-checkout", new MutationContext("admin", new Dictionary<string, string>())),
    initialState);

var approved = engine.Execute(
    new EnableFeatureMutation("new-checkout", new MutationContext("admin", new Dictionary<string, string>
    {
        ["approvedBy"] = "release-manager"
    })),
    denied.State);

SelfCheck(denied, approved);

Print(denied);
Print(approved);

Console.ReadLine();

static void Print(MutationResult result)
{
    Console.WriteLine($"{result.AuditEntry.OperationName}: {result.AuditEntry.Decision}");
    Console.WriteLine($"  Reason: {result.Message}");
    Console.WriteLine($"  Feature enabled: {result.State.Flags["new-checkout"]}");
    Console.WriteLine($"  Approved by: {result.AuditEntry.ApprovedBy ?? "(none)"}");
    Console.WriteLine();
}

static void SelfCheck(MutationResult denied, MutationResult approved)
{
    if (denied.Applied || denied.State.Flags["new-checkout"])
        throw new InvalidOperationException("Denied mutation changed state.");

    if (!approved.Applied || !approved.State.Flags["new-checkout"])
        throw new InvalidOperationException("Approved mutation did not change state.");

    if (denied.AuditEntry.Decision != "Denied" || approved.AuditEntry.Decision != "Applied")
        throw new InvalidOperationException("Audit decisions were not recorded.");
}

internal sealed record FeatureFlagsState(IReadOnlyDictionary<string, bool> Flags);

internal sealed record MutationContext(
    string RequestedBy,
    IReadOnlyDictionary<string, string> Metadata);

internal sealed record MutationIntent(
    string OperationName,
    string Category,
    string Description,
    MutationRiskLevel RiskLevel);

internal enum MutationRiskLevel
{
    Low,
    High
}

internal sealed record AuditEntry(
    string OperationName,
    string RequestedBy,
    string Decision,
    string Message,
    string? ApprovedBy,
    DateTimeOffset RecordedAt);

internal sealed record MutationResult(
    FeatureFlagsState State,
    bool Applied,
    string Message,
    AuditEntry AuditEntry);

internal sealed class EnableFeatureMutation(string featureName, MutationContext context)
{
    public string FeatureName { get; } = featureName;
    public MutationContext Context { get; } = context;

    public MutationIntent Intent { get; } = new(
        OperationName: "EnableFeature",
        Category: "FeatureFlags",
        Description: "Enables a feature flag.",
        RiskLevel: MutationRiskLevel.High);

    public string? Validate()
    {
        return string.IsNullOrWhiteSpace(FeatureName) ? "Feature name is required." : null;
    }

    public FeatureFlagsState Apply(FeatureFlagsState state)
    {
        var flags = new Dictionary<string, bool>(state.Flags)
        {
            [FeatureName] = true
        };

        return state with { Flags = flags };
    }
}

internal sealed class RequireApprovalPolicy
{
    public string? DenialReason(EnableFeatureMutation mutation)
    {
        return mutation.Intent.RiskLevel == MutationRiskLevel.High
            && !mutation.Context.Metadata.ContainsKey("approvedBy")
                ? "High-risk changes require approval."
                : null;
    }
}

internal sealed class MutationEngine(RequireApprovalPolicy policy)
{
    public MutationResult Execute(EnableFeatureMutation mutation, FeatureFlagsState state)
    {
        var error = mutation.Validate() ?? policy.DenialReason(mutation);
        if (error is not null)
            return Result(mutation, state, applied: false, decision: "Denied", message: error);

        return Result(mutation, mutation.Apply(state), applied: true, decision: "Applied", message: "Feature enabled.");
    }

    private static MutationResult Result(
        EnableFeatureMutation mutation,
        FeatureFlagsState state,
        bool applied,
        string decision,
        string message)
    {
        mutation.Context.Metadata.TryGetValue("approvedBy", out var approvedBy);

        return new MutationResult(
            state,
            applied,
            message,
            new AuditEntry(
                mutation.Intent.OperationName,
                mutation.Context.RequestedBy,
                decision,
                message,
                approvedBy,
                DateTimeOffset.UtcNow));
    }
}
