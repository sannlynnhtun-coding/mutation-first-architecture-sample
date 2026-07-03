# Mutation First Architecture Sample

This is a small .NET 10 console app that explains **mutation-first architecture** with one simple example: enabling a feature flag.

In normal code, a feature flag might be changed directly:

```csharp
flags["new-checkout"] = true;
```

In mutation-first architecture, the state change becomes a named operation:

```csharp
new EnableFeatureMutation("new-checkout", context)
```

That mutation is then validated, checked by policy, applied to state, and recorded for audit.

## Project Layout

```text
MutationFirstArchitectureSample.slnx
MutationFirstArchitectureSample/
  MutationFirstArchitectureSample.csproj
  Program.cs
```

Everything lives in `Program.cs` so junior developers can read the whole flow in one file.

## Project Overview

The sample starts with one disabled feature flag:

```text
new-checkout = false
```

Then the app tries to enable it twice:

1. First attempt has no approval, so the mutation is denied.
2. Second attempt has `approvedBy = release-manager`, so the mutation is applied.

The important idea is this:

> The mutation describes what should change. The engine controls how the change is validated, allowed, applied, and audited.

## Business Workflow

```mermaid
flowchart TD
    A["Start with feature disabled"] --> B["Create EnableFeatureMutation"]
    B --> C["Validate mutation input"]
    C --> D{"Is input valid?"}
    D -- "No" --> E["Deny mutation"]
    D -- "Yes" --> F["Check approval policy"]
    F --> G{"High risk and approved?"}
    G -- "No approval" --> E
    G -- "Approved" --> H["Apply mutation to state"]
    H --> I["Record audit entry"]
    E --> I
    I --> J["Return MutationResult"]
```

## Code Flow

```mermaid
flowchart TD
    A["Program creates FeatureFlagsState"] --> B["Program creates MutationEngine"]
    B --> C["Create mutation without approval"]
    C --> D["MutationEngine.Execute"]
    D --> E["EnableFeatureMutation.Validate"]
    E --> F["RequireApprovalPolicy.DenialReason"]
    F --> G["Return Denied MutationResult"]
    G --> H["Create mutation with approvedBy metadata"]
    H --> I["MutationEngine.Execute"]
    I --> J["EnableFeatureMutation.Validate"]
    J --> K["RequireApprovalPolicy.DenialReason"]
    K --> L["EnableFeatureMutation.Apply"]
    L --> M["Return Applied MutationResult"]
    M --> N["SelfCheck verifies both results"]
    N --> O["Print results"]
```

## How To Read `Program.cs`

Read the file from top to bottom:

1. The first block creates the starting state: `new-checkout` is disabled.
2. `MutationEngine` is created with one policy: `RequireApprovalPolicy`.
3. The first `engine.Execute(...)` call tries the mutation without approval.
4. The second `engine.Execute(...)` call tries the mutation with approval.
5. `SelfCheck(...)` proves the denied mutation did not change state and the approved mutation did.
6. The type declarations at the bottom define the small mutation-first model used by the sample.

The most important method is `MutationEngine.Execute(...)`:

```csharp
var error = mutation.Validate() ?? policy.DenialReason(mutation);
```

That line means:

1. Check if the mutation itself is valid.
2. If it is valid, check if policy allows it.
3. If either check fails, return a denied result.
4. Otherwise apply the mutation and return an applied result.

## Key Types

- `FeatureFlagsState`: holds the current feature flags.
- `EnableFeatureMutation`: names the operation and knows how to apply the change.
- `MutationContext`: stores who requested the change and metadata like approval.
- `RequireApprovalPolicy`: blocks high-risk mutations without approval.
- `MutationEngine`: runs validation, policy, execution, and audit recording.
- `MutationResult`: returns the final state, decision, message, and audit entry.
- `AuditEntry`: records what happened, who requested it, and whether approval existed.

## Run

```powershell
dotnet build MutationFirstArchitectureSample.slnx
dotnet run --project MutationFirstArchitectureSample\MutationFirstArchitectureSample.csproj
```

Expected output:

```text
EnableFeature: Denied
  Reason: High-risk changes require approval.
  Feature enabled: False
  Approved by: (none)

EnableFeature: Applied
  Reason: Feature enabled.
  Feature enabled: True
  Approved by: release-manager
```

Press Enter to exit the app.

## What To Notice

- The denied mutation does not change state.
- The approved mutation returns a new state with `new-checkout = true`.
- Both attempts produce an audit entry.
- `SelfCheck` fails fast if the main behavior breaks.
