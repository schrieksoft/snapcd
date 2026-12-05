// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using System.Text.Json.Serialization;

namespace SnapCd.Contracts;


public enum InputType
{
    String,
    NotString,
}

public enum InputKind
{
    Param,
    EnvVar
}

public enum DesiredStateHeadline
{
    Applied,
    Destroyed
}

public enum PolicyEvaluateOn
{
    ApplyAndDestroy,
    ApplyOnly,
    DestroyOnly
}

public enum PulumiPolicyEvaluateOn
{
    ApplyOnly
}

public enum PulumiPolicyRuntime
{
    Python,
    NodeJS
}

public enum PolicyEngine
{
    Terraform,
    Pulumi
}

public enum PolicySourceKind
{
    Inline,
    Remote,
    Local
}

public enum PolicyScope
{
    Module,
    Namespace
}

public enum PolicyOutcome
{
    Passed,
    SoftWarned,
    HardDenied
}

public enum CancellationReason
{
    UserRequested,
    ApprovalDeclined,
    ApprovalTimeout,
    PolicyDenied
}

public enum SourceType
{
    Git,
    Registry,
    S3,
    Http,
    Https,
    Gcs,
    Mercurial,
    Unknown
}

public enum SourceRevisionType
{
    Default,
    SemanticVersionRange
}

public enum WaitForApplyDependencies
{
    Always,
    Never,
    OnFirstApply
}

public enum WaitForDestroyDependencies
{
    Always,
    Never
}

public enum OutputSetDownstreamRestriction
{
    All,
    SensitiveOnly
}

/// <summary>
/// Whether a Namespace or Module below this one may set its own value for a setting. Null allows an
/// override, which is what a Namespace that says nothing allows.
/// </summary>
public enum OverridePolicy
{
    /// <summary>This Namespace's value is used throughout its subtree.</summary>
    Forbidden
}

/// <summary>
/// The same, for a setting whose values can be ordered from permissive to strict. Null allows an
/// override.
/// </summary>
public enum OrderedOverridePolicy
{
    /// <summary>This Namespace's value is used throughout its subtree.</summary>
    Forbidden,

    /// <summary>A Namespace or Module below this one may only tighten the value, never loosen it.</summary>
    OnlyStricter
}

/// <summary>
/// Who a downstream output restriction does not apply to. Null takes the value from above; Nobody
/// states the same outcome explicitly, so that it can be set on a Module or pinned on a Namespace.
/// </summary>
public enum OutputSetDownstreamRestrictionExemption
{
    /// <summary>Modules in the Namespace that carries the restriction, or in any Namespace below it.</summary>
    OwnNamespaceAndDescendants,

    /// <summary>Modules in the Namespace that carries the restriction.</summary>
    OwnNamespace,

    /// <summary>No one. Every consumer that has not been supplied the Output is withheld from.</summary>
    Nobody
}

public enum PrincipalDiscriminator
{
    User,
    ServicePrincipal
}

public enum DefinitionInputType
{
    /// <summary>Deprecated. The id of the top-level Namespace.</summary>
    StackId,
    /// <summary>Deprecated. The name of the top-level Namespace.</summary>
    StackName,
    NamespaceId,
    NamespaceName,
    ModuleId,
    ModuleName,
    SourceRevision,
    SourceUrl,
    SourceSubdirectory
}

public enum StateManagementEngine
{
    OpenTofu,
    Terraform,
    Pulumi
}

/// <summary>What an engine can be asked to do, so a new engine declares its own answer here.</summary>
public static class StateManagementEngineCapabilities
{
    /// <summary>
    /// Whether state migrations - move, import, remove, list, split, transfer - can run on this
    /// engine. They drive `terraform state` operations, which the Terraform lineage has and Pulumi
    /// does not; Pulumi's own state commands differ enough that the steps are not equivalent.
    /// </summary>
    public static bool SupportsStateMigrations(this StateManagementEngine engine) =>
        engine switch
        {
            StateManagementEngine.OpenTofu => true,
            StateManagementEngine.Terraform => true,
            StateManagementEngine.Pulumi => false,
            _ => false
        };

    /// <summary>
    /// Whether this engine can be asked what an upstream's predicted outputs would do to it. A
    /// probe plans with values that are not yet known, which needs the planner to carry an unknown
    /// through; Pulumi's plan model has no equivalent.
    /// </summary>
    public static bool SupportsProbes(this StateManagementEngine engine) =>
        engine switch
        {
            StateManagementEngine.OpenTofu => true,
            StateManagementEngine.Terraform => true,
            StateManagementEngine.Pulumi => false,
            _ => false
        };
}

public enum PulumiCommandTask
{
    Init,
    Plan,
    Apply,
    Destroy,
    Output
}

public enum PulumiFlag
{
    // Init — Login
    CloudUrl,
    LoginLocal,
    LoginCloud,
    DefaultOrg,
    Insecure,
    OidcExpiration,
    OidcOrg,
    OidcTeam,
    OidcToken,
    OidcUser,

    // Init — Stack Select
    StackName,
    SecretsProvider,
    CreateStack,

    // Plan/Apply/Destroy shared
    ConfigFile,
    Debug,
    Diff,
    ExpectNoChanges,
    Json,
    Message,
    Parallel,
    Refresh,
    RunProgram,
    ShowConfig,
    ShowFullOutput,
    ShowReads,
    ShowReplacementSteps,
    ShowSames,
    ShowSecrets,
    SuppressOutputs,
    SuppressProgress,
    TargetDependents,
    ExcludeDependents,
    Neo,

    // Plan only
    ImportFile,

    // Apply only
    ContinueOnError,
    SkipPreview,
    Strict,

    // Destroy only
    ExcludeProtected,
    Remove,

    // Output
    Shell,

    // Global
    Color,
    Verbose,
    Emoji
}

public enum PulumiArrayFlag
{
    PolicyPack,
    PolicyPackConfig,
    AttachDebugger,
    Target,
    Replace,
    Exclude,
    TargetReplace,
    Config
}

public enum TerraformCommandTask
{
    Init,
    Plan,
    Apply,
    Destroy,
    Output
}

public enum TerraformFlag
{
    // Init
    ForceCopy,
    FromModule,
    GetPlugins,
    LockTimeout,
    Lockfile,
    MigrateState,
    Plugin,
    Reconfigure,
    TestDirectory,
    Upgrade,

    // Plan/Apply/Destroy shared
    CompactWarnings,
    Concurrency,
    Lock,
    NoColor,
    Parallelism,
    Refresh,
    RefreshOnly,

    // Plan only
    DetailedExitcode,
    GenerateConfigOut,

    // Apply only
    CreateBeforeDestroy,

    // Output only
    Raw,
}

public enum TerraformArrayFlag
{
    Target,
    Replace,
    Exclude,
    Var,
    BackendConfig,
}

public enum HookTask
{
    Init,
    Plan,
    PlanDestroy,
    Apply,
    Destroy,
    Output,
    Validate
}

public enum HookPhase
{
    Before,
    After
}

public enum StackTriggerBehaviour
{
    DoNotTrigger,
    TriggerAllImmediately
}

public enum OrganizationRole
{
    Owner,
    Contributor,
    Reader,
    /// <summary>Deprecated. The same role as <see cref="NamespaceCreator"/>.</summary>
    StackCreator,
    IdentityAccessManager,
    IdentityAccessMetadataReader,
    JobManager,
    SourceChangeNotifier,
    SubscriptionManager,
    /// <summary>Deprecated. The same role as <see cref="NamespaceContributor"/>.</summary>
    StackContributor,
    /// <summary>Deprecated. The same role as <see cref="NamespaceReader"/>.</summary>
    StackReader,
    /// <summary>Deprecated. The same role as <see cref="NamespaceMetadataReader"/>.</summary>
    StackMetadataReader,
    RunnerCreator,
    RunnerContributor,
    RunnerReader,
    AgentCreator,
    AgentContributor,
    AgentReader,
    SourceRefresherPreselectionCreator,
    SourceRefresherPreselectionContributor,
    SourceRefresherPreselectionReader,
    IntegrationCreator,
    IntegrationContributor,
    IntegrationReader,
    StateStoreCreator,
    StateStoreContributor,
    StateStoreReader,

    /// <summary>Create a Namespace with nothing above it.</summary>
    NamespaceCreator,

    /// <summary>Contribute to every Namespace and Module.</summary>
    NamespaceContributor,

    /// <summary>Read every Namespace and Module.</summary>
    NamespaceReader,

    /// <summary>Read the name and id of every Namespace and Module.</summary>
    NamespaceMetadataReader,
}

public enum StackRole
{
    Owner,
    Contributor,
    Reader,
    MetadataReader,
    NamespaceCreator,
    IdentityAccessManager,
    JobManager
}

public enum NamespaceRole
{
    Owner,
    Contributor,
    Reader,
    MetadataReader,
    ModuleCreator,
    IdentityAccessManager,
    JobManager,

    /// <summary>Create a Namespace under the one the role is granted on, or under any below it.</summary>
    NestedNamespaceCreator
}

public enum ModuleRole
{
    Owner,
    Contributor,
    Reader,
    MetadataReader,
    IdentityAccessManager,
    JobManager
}

public enum RunnerRole
{
    Owner,
    Contributor,
    Reader,
    MetadataReader,
    IdentityAccessManager
}

public enum AgentRole
{
    Owner,
    Contributor,
    Reader,
    MetadataReader,
    IdentityAccessManager
}

public enum IntegrationRole
{
    Owner,
    Contributor,
    Reader,
    MetadataReader,
    IdentityAccessManager
}

public enum StateStoreRole
{
    Owner,
    Contributor,
    Reader,
    IdentityAccessManager
}

public enum MissionType
{
    AutoDiagnose,
    ApprovalRecommend,
    SummarizeJob,
    AutoFix
}

/// <summary>What kind of thing AutoDiagnose / AutoFix concluded about an unsuccessful run. The mission picks exactly one; 'Unknown' is the fallback when nothing else fits.</summary>
// Wire-stable string values (stored via HasConversion<string> and round-tripped from the sidecar's
// report_diagnosis_category MCP tool); add values at the end, never rename.
public enum DiagnosisCategory
{
    Unknown,
    ProviderTransient,
    ProviderAuth,
    ModuleCode,
    Configuration,
    StateDrift,
    Dependency,
    Quota,
    DeclinedApproval,
    ExternalMutation
}

public enum MissionStatus
{
    Pending,
    /// <summary>Mission-level only. Nothing sets it; the status persists as text and rows carry it.</summary>
    WaitingForAgent,
    /// <summary>Mission-level only. Nothing sets it; the status persists as text and rows carry it.</summary>
    BlockedAgentNotAssigned,
    Running,
    AwaitingReconnect,
    Succeeded,
    Failed,
    Cancelled,
    TimedOut
}


public enum GroupMemberDiscriminator
{
    Base,
    User,
    ServicePrincipal,
    Group
}

public enum NamespaceTriggerBehaviour
{
    DoNotTrigger,
    TriggerAllImmediately
}

/// <summary>No longer acted on: a Namespace Input is used by every Module at or below its Namespace, whichever member is stored.</summary>
public enum NamespaceInputUsageMode
{
    UseIfSelected,
    UseByDefault
}

public enum RoleAssignmentPrincipalDiscriminator
{
    Base,
    User,
    ServicePrincipal,
    Group
}

public enum SecretDiscriminator
{
    StackSecret,
    NamespaceSecret,
    ModuleSecret,
    SecretOutput,
    SecretSignalOutput
}

public enum CancellationType
{
    AfterCurrent,
    ImmediateKill
}

public enum NamespaceInputSource
{
    Literal,
    Definition,
    NamespaceSecret
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ModuleInputSource
{
    Literal,
    ModuleOutput,
    NamespaceParam,
    Definition,
    ModuleOutputSet,
    ModuleSecret
}

public enum PlanAction
{
    Noop,
    Create,
    Update,
    Delete,
    Replace
}

/// <summary>
/// What a log entry's LogCorrelationId holds. A step that runs more than once in one job sets
/// the pair so its runs can be told apart; ProbeWave means the id is a ProbeWave's.
/// </summary>
public enum LogCorrelationDiscriminator
{
    ProbeWave
}

public enum LogSource
{
    // 0 is deliberate: pre-existing persisted log entries have no "source" field,
    // so default deserialization maps them to Runner — which matches the historical truth.
    Runner = 0,
    Server = 1
}

public enum FavoriteTargetType
{
    Namespace,
    Module
}

/// <summary>What a UserColor is attached to.</summary>
// Deliberately separate from FavoriteTargetType despite having the same members today: the two
// are independent features and should be free to diverge (colouring a Runner would make sense;
// starring one is a different question).
public enum ColorTargetType
{
    Namespace,
    Module
}
