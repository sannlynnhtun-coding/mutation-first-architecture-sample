# Mutation First Architecture Sample

A small .NET 10 console sample that shows mutation-first architecture with one business operation: enabling a feature flag.

The point of the sample is to make a state change explicit. Instead of directly setting `new-checkout = true`, the app creates an `EnableFeatureMutation`, validates it, checks policy, applies it, and records an audit entry.

## Project Layout

```text
MutationFirstArchitectureSample.slnx
MutationFirstArchitectureSample/
  MutationFirstArchitectureSample.csproj
  Program.cs
```

## Workflow

The console app runs the same mutation twice:

1. Starts with the `new-checkout` feature disabled.
2. Tries to enable it without approval.
3. `RequireApprovalPolicy` denies the high-risk mutation.
4. Tries again with `approvedBy = release-manager`.
5. `MutationEngine` validates the mutation, allows it, applies it to immutable state, and records an audit entry.
6. `SelfCheck` throws if the denied mutation changes state, the approved mutation fails, or audit decisions are missing.

## Run

```powershell
dotnet build MutationFirstArchitectureSample.slnx
dotnet run --project MutationFirstArchitectureSample\MutationFirstArchitectureSample.csproj
```

The app prints the denied and applied mutation results. Press Enter to exit.

## Key Types

- `EnableFeatureMutation`: names the operation, validates input, and applies the state change.
- `RequireApprovalPolicy`: blocks high-risk mutations unless approval metadata exists.
- `MutationEngine`: runs validation, policy, execution, and audit recording.
- `FeatureFlagsState`: immutable state snapshot for feature flags.
- `AuditEntry`: records what happened, who requested it, the decision, and approval metadata.
