// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SnapCd.Contracts;
using SnapCd.Server.Core.Database;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Entities.Definition.IntegrationEvents;
using SnapCd.Server.Core.Entities.Definition.Missions;
using SnapCd.Server.Core.Entities.Definition.RoleAssignments.Org;
using SnapCd.Server.Core.Entities.Definition.Secrets.Scoped;
using SnapCd.Server.Core.Entities.Sagas;
using SnapCd.Server.Core.Enums;
using SnapCd.Server.Core.Services.Nonsecured.Integrations;
using SnapCd.Server.Core.Settings;
using SnapCd.Server.Core.Settings.DataSeeder;
using SnapCd.Server.Core.Settings.DataSeeder.ToSeed;
using SnapCd.Server.Core.StateMachine.Gatekeeping;

namespace SnapCd.Server.Core.Services.Nonsecured.DataSeeder;

public class DebugDataSeeder : ProductionDataSeeder
{
    // All "debug" entities — stack/namespace/module/runner share this id; secrets/SPs use suffix variants.
    protected static readonly Guid DebugEntityId = new("99999999-9999-9999-9999-999999999999");

    // A second module in the debug namespace, backed by the real snapcd-samples/mock-module-vpc repo
    // (branch autofixtest), used by the Mission Test Bench AutoFix test so the mission fixes a real repo.
    private static readonly Guid MockModuleVpcId = new("99999999-9999-9999-9999-999999999910");
    private static readonly Guid MonorepoTestingModuleId = new("99999999-9999-9999-9999-999999999911");

    /// <summary>
    /// A diamond: a's output feeds b and c, and d reads both. Separate Modules rather than edges on
    /// the ones above, whose topology other tests depend on. d is the shape's point: its two
    /// contributions resolve at different moments, so it is the only Module here that waits for a
    /// second upstream.
    /// </summary>
    private static readonly Guid DiamondAModuleId = new("99999999-9999-9999-9999-999999999940");
    private static readonly Guid DiamondBModuleId = new("99999999-9999-9999-9999-999999999941");
    private static readonly Guid DiamondCModuleId = new("99999999-9999-9999-9999-999999999942");
    private static readonly Guid DiamondDModuleId = new("99999999-9999-9999-9999-999999999943");

    /// <summary>
    /// Two consumers the change under test does not reach: e reads an output of a that does not
    /// move, and f reads one of b that does not. They are what proves a wave stays inside the
    /// blast radius rather than spreading to everything reachable.
    /// </summary>
    private static readonly Guid DiamondEModuleId = new("99999999-9999-9999-9999-999999999944");
    private static readonly Guid DiamondFModuleId = new("99999999-9999-9999-9999-999999999945");

    /// <summary>A second origin, which b also reads, so b can be owed a probe by two waves at once.</summary>
    private static readonly Guid DiamondGModuleId = new("99999999-9999-9999-9999-999999999946");

    private static readonly Guid DebugUserId = new("99999999-9999-9999-9999-999999999990");
    private static readonly Guid DebugStackReaderUserId = new("99999999-9999-9999-9999-999999999996");
    private static readonly Guid DebugStackMetadataReaderUserId = new("99999999-9999-9999-9999-999999999997");
    private static readonly Guid DebugInfraOwnerUserId = new("99999999-9999-9999-9999-999999999998");
    private static readonly Guid DebugInfraOwnerNoMetadataUserId = new("99999999-9999-9999-9999-999999999989");
    private static readonly Guid DebugInfraReaderUserId = new("99999999-9999-9999-9999-999999999987");
    private static readonly Guid DebugNoRolesUserId = new("99999999-9999-9999-9999-999999999988");

    // Every preseeded debug user shares this, so switching between them needs no lookup.
    private const string DebugUserPassword = "Debug#123";

    private static readonly Guid DebugSpId = new("99999999-9999-9999-9999-999999999991");
    private static readonly Guid DebugSpTerraformerId = new("99999999-9999-9999-9999-999999999992");
    private static readonly Guid DebugSpRunnerId = new("99999999-9999-9999-9999-999999999993");
    private static readonly Guid DebugSpFederatedRunnerId = new("99999999-9999-9999-9999-999999999996");
    private static readonly Guid DebugFederatedRunnerId = new("99999999-9999-9999-9999-999999999997");
    private static readonly Guid DebugFederatedCredentialId = new("99999999-9999-9999-9999-999999999998");
    private static readonly Guid DebugSpTestTarget1Id = new("99999999-9999-9999-9999-999999999994");
    private static readonly Guid DebugSpTestTarget2Id = new("99999999-9999-9999-9999-999999999995");

    private static readonly Guid DebugStackSecretId = new("99999999-9999-9999-9999-999999999901");
    private static readonly Guid DebugNamespaceSecretId = new("99999999-9999-9999-9999-999999999902");
    private static readonly Guid DebugModuleSecretId = new("99999999-9999-9999-9999-999999999903");

    private static readonly Guid DebugIntegrationId = new("99999999-9999-9999-9999-999999999920");
    private static readonly Guid DebugIntegrationEventJobFailedId = new("99999999-9999-9999-9999-999999999921");
    private static readonly Guid DebugIntegrationEventJobSucceededId = new("99999999-9999-9999-9999-999999999922");
    private static readonly Guid DebugIntegrationEventJobAwaitingApprovalId = new("99999999-9999-9999-9999-999999999923");
    private static readonly Guid DebugIntegrationEventJobCancelledId = new("99999999-9999-9999-9999-999999999924");
    private static readonly Guid DebugIntegrationEventMilestoneId = new("99999999-9999-9999-9999-999999999925");

    private readonly DebugDataSeederSettings _debugSettings;
    protected readonly Guid PreseededOrganizationId;
    private readonly Guid _preseededAgentId;
    private readonly Guid _preseededStackId;
    private readonly Guid _preseededRunnerId;
    private readonly IServiceProvider _serviceProvider;

    public DebugDataSeeder(
        IServiceProvider serviceProvider,
        SnapCdDbContext dbContext,
        IOptions<ProductionDataSeederSettings> productionOptions,
        IOptions<ServerSettings> serverOptions,
        IOptions<DebugDataSeederSettings> debugOptions)
        : base(serviceProvider, dbContext, productionOptions, serverOptions)
    {
        _debugSettings = debugOptions.Value;
        _debugServerSettings = serverOptions.Value;
        PreseededOrganizationId = productionOptions.Value.Preseeded.Organization.Id ?? PreseededSettings.DefaultId;
        _preseededAgentId = productionOptions.Value.Preseeded.Agent.Id ?? PreseededSettings.DefaultAgentId;
        _preseededStackId = productionOptions.Value.Preseeded.Stack.Id ?? PreseededSettings.DefaultId;
        _preseededRunnerId = productionOptions.Value.Preseeded.Runner.Id ?? PreseededSettings.DefaultId;
        _serviceProvider = serviceProvider;
    }

    private readonly ServerSettings _debugServerSettings;

    public override async Task SeedAsync()
    {
        await base.SeedAsync();

        await using var asyncServiceScope = _serviceProvider.CreateAsyncScope();

        await SeedDebugUser(asyncServiceScope);
        await SeedDebugServicePrincipals();
        await SeedDebugStackNamespaceModuleRunner(asyncServiceScope);
        await SeedDebugFederatedRunner(asyncServiceScope);
        await SeedDebugSecrets(asyncServiceScope);
        await SeedDebugIntegration(asyncServiceScope);
        await SeedConfiguredUsers(asyncServiceScope);

        // Last: the grants point at the Runner, Agent, Stack and Integration seeded above.
        await SeedPermissionTestUsers(asyncServiceScope);
    }

    private async Task SeedDebugUser(AsyncServiceScope asyncServiceScope)
    {
        var debugUser = new UserToPreseed
        {
            Id = DebugUserId,
            Name = "debug@preseeded.io",
            Password = DebugUserPassword,
            OrganizationId = PreseededOrganizationId
        };
        await CreatePreseededUser(asyncServiceScope, debugUser);

        var userManager = asyncServiceScope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var dbUser = await userManager.FindByNameAsync(debugUser.Name);
        if (dbUser == null) return;

        await SyncOrganizationRoles(dbUser.Id, PreseededOrganizationId, [OrganizationRole.Owner]);
        await GrantSystemAdminRole(dbUser.Id);
    }

    /// <summary>
    /// Users for exercising the permission levels by hand. Each holds exactly one kind of grant, so
    /// what they can and cannot see is unambiguous. All share <see cref="DebugUserPassword"/> with
    /// the main debug user.
    /// </summary>
    private async Task SeedPermissionTestUsers(AsyncServiceScope asyncServiceScope)
    {
        var userManager = asyncServiceScope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<SnapCdDbContext>();

        var users = new (Guid Id, string Name)[]
        {
            (DebugStackReaderUserId, "stackreader@preseeded.io"),
            (DebugStackMetadataReaderUserId, "stackmetadatareader@preseeded.io"),
            (DebugInfraOwnerUserId, "infraowner@preseeded.io"),
            (DebugInfraOwnerNoMetadataUserId, "infraowner-no-metadata@preseeded.io"),
            (DebugInfraReaderUserId, "infrareader@preseeded.io"),
            // No grant at all: every list should be empty and say why, every control disabled.
            (DebugNoRolesUserId, "noroles@preseeded.io")
        };

        foreach (var (id, name) in users)
            await CreatePreseededUser(asyncServiceScope, new UserToPreseed
            {
                Id = id,
                Name = name,
                Password = DebugUserPassword,
                OrganizationId = PreseededOrganizationId
            });

        // Reader on the default Stack: reads it and everything under it, and nothing else.
        var stackReader = await userManager.FindByNameAsync("stackreader@preseeded.io");
        if (stackReader != null)
            AddStackRole(dbContext, stackReader.Id, _preseededStackId, NamespaceRole.Reader);

        // MetadataReader on the same Stack: names and ids only, so no Configuration tab.
        var metadataReader = await userManager.FindByNameAsync("stackmetadatareader@preseeded.io");
        if (metadataReader != null)
            AddStackRole(dbContext, metadataReader.Id, _preseededStackId, NamespaceRole.MetadataReader);

        // Owns the infrastructure, plus metadata read on the Stack. This is what the role is for:
        // they can find the Stack to supply the Runner to without reading its configuration.
        var infraOwner = await userManager.FindByNameAsync("infraowner@preseeded.io");
        if (infraOwner != null)
        {
            AddRunnerRole(dbContext, infraOwner.Id, _preseededRunnerId, RunnerRole.Owner);
            AddAgentRole(dbContext, infraOwner.Id, _preseededAgentId, AgentRole.Owner);
            AddIntegrationRole(dbContext, infraOwner.Id, DebugIntegrationId, IntegrationRole.Owner);
            AddStateStoreRole(dbContext, infraOwner.Id, PreseededSettings.DefaultId, StateStoreRole.Owner);
            AddStackRole(dbContext, infraOwner.Id, _preseededStackId, NamespaceRole.MetadataReader);
        }

        // The same, without the metadata role, so the two can be compared: this one owns the
        // Runner and cannot find any Stack to supply it to.
        var infraOwnerNoMetadata = await userManager.FindByNameAsync("infraowner-no-metadata@preseeded.io");
        if (infraOwnerNoMetadata != null)
        {
            AddRunnerRole(dbContext, infraOwnerNoMetadata.Id, _preseededRunnerId, RunnerRole.Owner);
            AddAgentRole(dbContext, infraOwnerNoMetadata.Id, _preseededAgentId, AgentRole.Owner);
            AddIntegrationRole(dbContext, infraOwnerNoMetadata.Id, DebugIntegrationId, IntegrationRole.Owner);
            AddStateStoreRole(dbContext, infraOwnerNoMetadata.Id, PreseededSettings.DefaultId, StateStoreRole.Owner);
        }

        // Reads the infrastructure without owning it: sees the Runner, Agent and Integration
        // and their supplies, and cannot change any of them or manage their roles.
        var infraReader = await userManager.FindByNameAsync("infrareader@preseeded.io");
        if (infraReader != null)
        {
            AddRunnerRole(dbContext, infraReader.Id, _preseededRunnerId, RunnerRole.Reader);
            AddAgentRole(dbContext, infraReader.Id, _preseededAgentId, AgentRole.Reader);
            AddIntegrationRole(dbContext, infraReader.Id, DebugIntegrationId, IntegrationRole.Reader);
            AddStateStoreRole(dbContext, infraReader.Id, PreseededSettings.DefaultId, StateStoreRole.Reader);
            AddStackRole(dbContext, infraReader.Id, _preseededStackId, NamespaceRole.MetadataReader);
        }

        await dbContext.SaveChangesAsync();
    }

    /// <summary>A role on the preseeded Stack, held on the root Namespace of its id.</summary>
    private void AddStackRole(SnapCdDbContext dbContext, Guid userId, Guid stackId, NamespaceRole role)
    {
        if (dbContext.Set<UserNamespaceRoleAssignment>().Any(ra =>
                ra.UserId == userId && ra.NamespaceId == stackId && ra.RoleName == role))
            return;

        dbContext.Set<UserNamespaceRoleAssignment>().Add(new UserNamespaceRoleAssignment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            NamespaceId = stackId,
            OrganizationId = PreseededOrganizationId,
            RoleName = role
        });
    }

    private void AddRunnerRole(SnapCdDbContext dbContext, Guid userId, Guid runnerId, RunnerRole role)
    {
        if (dbContext.Set<UserRunnerRoleAssignment>().Any(ra =>
                ra.UserId == userId && ra.RunnerId == runnerId && ra.RoleName == role))
            return;

        dbContext.Set<UserRunnerRoleAssignment>().Add(new UserRunnerRoleAssignment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RunnerId = runnerId,
            OrganizationId = PreseededOrganizationId,
            RoleName = role
        });
    }

    private void AddAgentRole(SnapCdDbContext dbContext, Guid userId, Guid agentId, AgentRole role)
    {
        if (dbContext.Set<UserAgentRoleAssignment>().Any(ra =>
                ra.UserId == userId && ra.AgentId == agentId && ra.RoleName == role))
            return;

        dbContext.Set<UserAgentRoleAssignment>().Add(new UserAgentRoleAssignment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AgentId = agentId,
            OrganizationId = PreseededOrganizationId,
            RoleName = role
        });
    }

    private void AddIntegrationRole(SnapCdDbContext dbContext, Guid userId, Guid integrationId, IntegrationRole role)
    {
        if (dbContext.Set<UserIntegrationRoleAssignment>().Any(ra =>
                ra.UserId == userId && ra.IntegrationId == integrationId && ra.RoleName == role))
            return;

        dbContext.Set<UserIntegrationRoleAssignment>().Add(new UserIntegrationRoleAssignment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            IntegrationId = integrationId,
            OrganizationId = PreseededOrganizationId,
            RoleName = role
        });
    }

    private void AddStateStoreRole(SnapCdDbContext dbContext, Guid userId, Guid stateStoreId, StateStoreRole role)
    {
        if (dbContext.Set<UserStateStoreRoleAssignment>().Any(ra =>
                ra.UserId == userId && ra.StateStoreId == stateStoreId && ra.RoleName == role))
            return;

        dbContext.Set<UserStateStoreRoleAssignment>().Add(new UserStateStoreRoleAssignment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            StateStoreId = stateStoreId,
            OrganizationId = PreseededOrganizationId,
            RoleName = role
        });
    }

    private async Task SeedDebugServicePrincipals()
    {
        var sps = new (Guid Id, string ClientId)[]
        {
            (DebugSpId, "debug"),
            (DebugSpTerraformerId, "debugTerraformer"),
            (DebugSpRunnerId, "debugRunner"),
            (DebugSpTestTarget1Id, "debugTestTarget1"),
            (DebugSpTestTarget2Id, "debugTestTarget2"),
        };

        foreach (var (id, clientId) in sps)
        {
            await CreateOrUpdateApplication(new ServicePrincipalToSeed
            {
                Id = id,
                ClientId = clientId,
                ClientSecret = clientId,
                ClientType = "confidential",
                DisplayName = clientId,
                Scopes = ["snapcd_scope"],
                ConsentType = null,
                LoginRedirectUri = null,
                LogoutRedirectUri = null,
                OrganizationId = PreseededOrganizationId,
                IsServicePrincipal = true
            });
            await SyncServicePrincipalOrganizationRoles(id, PreseededOrganizationId, [OrganizationRole.Owner]);
        }
    }

    // A Service Principal with no client secret, authenticating only through a Federated
    // Credential, and a Runner bound to it. The issuer is this Server: it publishes a discovery
    // document and a JWKS, so an assertion it signed itself validates without any other process.
    private async Task SeedDebugFederatedRunner(AsyncServiceScope asyncServiceScope)
    {
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<SnapCdDbContext>();

        await CreateOrUpdateApplication(new ServicePrincipalToSeed
        {
            Id = DebugSpFederatedRunnerId,
            ClientId = "debugFederatedRunner",
            ClientSecret = null,
            ClientType = "confidential",
            DisplayName = "debugFederatedRunner",
            Scopes = ["snapcd_scope"],
            ConsentType = null,
            LoginRedirectUri = null,
            LogoutRedirectUri = null,
            OrganizationId = PreseededOrganizationId,
            IsServicePrincipal = true
        });
        await SyncServicePrincipalOrganizationRoles(DebugSpFederatedRunnerId, PreseededOrganizationId, [OrganizationRole.Owner]);

        var issuer = $"{_debugServerSettings.Host.TrimEnd('/')}/";

        var existingCredential = await dbContext.ServicePrincipalFederatedCredentials
            .FirstOrDefaultAsync(c => c.Id == DebugFederatedCredentialId);

        if (existingCredential == null)
        {
            dbContext.ServicePrincipalFederatedCredentials.Add(new ServicePrincipalFederatedCredential
            {
                Id = DebugFederatedCredentialId,
                OrganizationId = PreseededOrganizationId,
                ServicePrincipalId = DebugSpFederatedRunnerId,
                Name = "debug-local",
                Issuer = issuer,
                Subject = "system:serviceaccount:snapcd:debug-runner",
                Audience = "snapcd",
                CreatedDateTime = DateTime.UtcNow
            });
        }
        else
        {
            existingCredential.ServicePrincipalId = DebugSpFederatedRunnerId;
            existingCredential.Name = "debug-local";
            existingCredential.Issuer = issuer;
            existingCredential.Subject = "system:serviceaccount:snapcd:debug-runner";
            existingCredential.Audience = "snapcd";
            existingCredential.IsDisabled = false;
        }

        var existingRunner = await dbContext.Runners.FirstOrDefaultAsync(r => r.Id == DebugFederatedRunnerId);
        if (existingRunner == null)
        {
            dbContext.Runners.Add(new Runner
            {
                Id = DebugFederatedRunnerId,
                ServicePrincipalId = DebugSpFederatedRunnerId,
                Name = "debugFederated",
                AllowMultipleInstances = true,
                IsSuppliedToAllModules = true,
                OrganizationId = PreseededOrganizationId
            });
        }
        else
        {
            existingRunner.Name = "debugFederated";
            existingRunner.ServicePrincipalId = DebugSpFederatedRunnerId;
            existingRunner.AllowMultipleInstances = true;
            existingRunner.IsSuppliedToAllModules = true;
            existingRunner.OrganizationId = PreseededOrganizationId;
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task SeedDebugStackNamespaceModuleRunner(AsyncServiceScope asyncServiceScope)
    {
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<SnapCdDbContext>();

        var existingRunner = await dbContext.Runners.FirstOrDefaultAsync(r => r.Id == DebugEntityId);
        if (existingRunner == null)
        {
            dbContext.Runners.Add(new Runner
            {
                Id = DebugEntityId,
                ServicePrincipalId = DebugSpRunnerId,
                Name = "debug",
                AllowMultipleInstances = true,
                IsSuppliedToAllModules = true,
                OrganizationId = PreseededOrganizationId
            });
        }
        else
        {
            existingRunner.Name = "debug";
            existingRunner.ServicePrincipalId = DebugSpRunnerId;
            existingRunner.AllowMultipleInstances = true;
            existingRunner.IsSuppliedToAllModules = true;
            existingRunner.OrganizationId = PreseededOrganizationId;
        }

        var existingStack = await dbContext.Stacks.FirstOrDefaultAsync(s => s.Id == DebugEntityId);
        if (existingStack == null)
        {
            dbContext.Stacks.Add(new Stack
            {
                Id = DebugEntityId,
                OrganizationId = PreseededOrganizationId,
                Name = "debug",
                CreatedDateTime = DateTime.UtcNow
            });
        }
        else
        {
            existingStack.Name = "debug";
            existingStack.OrganizationId = PreseededOrganizationId;
        }

        var existingNamespace = await dbContext.Namespaces.FirstOrDefaultAsync(n => n.Id == DebugEntityId);
        if (existingNamespace == null)
        {
            dbContext.Namespaces.Add(new Namespace
            {
                Id = DebugEntityId,
                OrganizationId = PreseededOrganizationId,
                StackId = DebugEntityId,
                Name = "debug",
                CreatedDateTime = DateTime.UtcNow
            });
        }
        else
        {
            existingNamespace.Name = "debug";
            existingNamespace.StackId = DebugEntityId;
            existingNamespace.OrganizationId = PreseededOrganizationId;
        }

        var existingModule = await dbContext.Modules.FirstOrDefaultAsync(m => m.Id == DebugEntityId);
        if (existingModule == null)
        {
            var debugModule = new Module
            {
                Id = DebugEntityId,
                OrganizationId = PreseededOrganizationId,
                NamespaceId = DebugEntityId,
                RunnerId = DebugEntityId,
                Name = "debug",
                SourceUrl = "https://github.com/schrieksoft/snapcd-samples.git",
                SourceRevision = "main",
                SourceSubdirectory = "dev/simple",
                SourceType = SourceType.Git,
                SourceRevisionType = SourceRevisionType.Default,
                CreatedDateTime = DateTime.UtcNow
            };
            debugModule.ModuleSaga = new ModuleSaga
            {
                CorrelationId = debugModule.Id,
                OrganizationId = PreseededOrganizationId,
                RowVersion = [],
                CurrentState = nameof(ModuleStateMachine.Gatekeeping),
                DesiredStateHeadline = DesiredStateHeadline.Applied,
                QueuedDesiredStateHeadline = null
            };
            dbContext.Modules.Add(debugModule);
        }
        else
        {
            existingModule.Name = "debug";
            existingModule.NamespaceId = DebugEntityId;
            existingModule.RunnerId = DebugEntityId;
            existingModule.OrganizationId = PreseededOrganizationId;
        }

        // A second module backed by the real mock-module-vpc repo (branch autofixtest) so the AutoFix
        // harness test gives the mission an actual repo to clone, fix, and open a PR against.
        const string mockSourceUrl = "https://github.com/snapcd-samples/mock-module-vpc.git";
        const string mockSourceRevision = "autofixtest";
        var existingMockModule = await dbContext.Modules.FirstOrDefaultAsync(m => m.Id == MockModuleVpcId);
        if (existingMockModule == null)
        {
            var mockModule = new Module
            {
                Id = MockModuleVpcId,
                OrganizationId = PreseededOrganizationId,
                NamespaceId = DebugEntityId,
                RunnerId = DebugEntityId,
                Name = "mock-module-vpc",
                SourceUrl = mockSourceUrl,
                SourceRevision = mockSourceRevision,
                SourceSubdirectory = "",
                SourceType = SourceType.Git,
                SourceRevisionType = SourceRevisionType.Default,
                CreatedDateTime = DateTime.UtcNow
            };
            mockModule.ModuleSaga = new ModuleSaga
            {
                CorrelationId = mockModule.Id,
                OrganizationId = PreseededOrganizationId,
                RowVersion = [],
                CurrentState = nameof(ModuleStateMachine.Gatekeeping),
                DesiredStateHeadline = DesiredStateHeadline.Applied,
                QueuedDesiredStateHeadline = null
            };
            dbContext.Modules.Add(mockModule);
        }
        else
        {
            existingMockModule.Name = "mock-module-vpc";
            existingMockModule.NamespaceId = DebugEntityId;
            existingMockModule.RunnerId = DebugEntityId;
            existingMockModule.OrganizationId = PreseededOrganizationId;
            existingMockModule.SourceUrl = mockSourceUrl;
            existingMockModule.SourceRevision = mockSourceRevision;
            existingMockModule.SourceSubdirectory = "";
        }

        // A third module on the public monorepo-testing fixture repo with the trigger path filter enabled, so
        // the full path-scoped refresh loop (watched-path union -> runner hashing + discovery -> closure
        // decision) is exercisable in any dev environment. Watches modules/app-a, which references
        // shared/network -> shared/naming; commits to the fixture's docs/ must not trigger it.
        const string monorepoTestingUrl = "https://github.com/schrieksoft/monorepo-testing.git";
        var existingMonorepoModule = await dbContext.Modules.FirstOrDefaultAsync(m => m.Id == MonorepoTestingModuleId);
        if (existingMonorepoModule == null)
        {
            var monorepoModule = new Module
            {
                Id = MonorepoTestingModuleId,
                OrganizationId = PreseededOrganizationId,
                NamespaceId = DebugEntityId,
                RunnerId = DebugEntityId,
                Name = "monorepo-testing-app-a",
                SourceUrl = monorepoTestingUrl,
                SourceRevision = "main",
                SourceSubdirectory = "modules/app-a",
                SourceType = SourceType.Git,
                SourceRevisionType = SourceRevisionType.Default,
                TriggerOnSourceChanged = true,
                TriggerPathFilterEnabled = true,
                CreatedDateTime = DateTime.UtcNow
            };
            monorepoModule.ModuleSaga = new ModuleSaga
            {
                CorrelationId = monorepoModule.Id,
                OrganizationId = PreseededOrganizationId,
                RowVersion = [],
                CurrentState = nameof(ModuleStateMachine.Gatekeeping),
                DesiredStateHeadline = DesiredStateHeadline.Applied,
                QueuedDesiredStateHeadline = null
            };
            dbContext.Modules.Add(monorepoModule);
        }
        else
        {
            existingMonorepoModule.Name = "monorepo-testing-app-a";
            existingMonorepoModule.NamespaceId = DebugEntityId;
            existingMonorepoModule.RunnerId = DebugEntityId;
            existingMonorepoModule.OrganizationId = PreseededOrganizationId;
            existingMonorepoModule.SourceUrl = monorepoTestingUrl;
            existingMonorepoModule.SourceRevision = "main";
            existingMonorepoModule.SourceSubdirectory = "modules/app-a";
            existingMonorepoModule.TriggerPathFilterEnabled = true;
        }

        // AutoFix is scoped to the mock module (not org-wide) so the existing AutoDiagnose harness tests
        // on the debug module keep dispatching AutoDiagnose; a failed job on mock-module-vpc dispatches
        // AutoFix (it takes precedence). Targets the preseeded default Agent (assigned to all modules).
        var existingAutoFix = await dbContext.ModuleMissions.FirstOrDefaultAsync(m =>
            m.ModuleId == MockModuleVpcId && m.AgentId == _preseededAgentId
            && m.OrganizationId == PreseededOrganizationId && m.MissionType == MissionType.AutoFix);
        if (existingAutoFix == null)
        {
            dbContext.ModuleMissions.Add(new ModuleMission
            {
                Id = Guid.NewGuid(),
                OrganizationId = PreseededOrganizationId,
                AgentId = _preseededAgentId,
                ModuleId = MockModuleVpcId,
                MissionType = MissionType.AutoFix,
                IsDisabled = false
            });
        }

        await SeedProbeDiamond(dbContext);

        await dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Four Modules wired as a diamond, for exercising a propagation wave end to end: a's plan
    /// changes an output, b and c each read it, and d reads both of theirs.
    ///
    /// The source points at the public fixture repo so the graph is clickable in a dev
    /// environment; the job harness answers every runner call itself and never fetches it.
    /// </summary>
    private async Task SeedProbeDiamond(SnapCdDbContext dbContext)
    {
        const string fixtureUrl = "https://github.com/schrieksoft/monorepo-testing.git";

        var names = new Dictionary<Guid, string>
        {
            [DiamondAModuleId] = "probe-diamond-a",
            [DiamondBModuleId] = "probe-diamond-b",
            [DiamondCModuleId] = "probe-diamond-c",
            [DiamondDModuleId] = "probe-diamond-d",
            [DiamondEModuleId] = "probe-diamond-e",
            [DiamondFModuleId] = "probe-diamond-f",
            [DiamondGModuleId] = "probe-diamond-g"
        };

        var existing = await dbContext.Modules
            .Where(m => names.Keys.Contains(m.Id))
            .Select(m => m.Id)
            .ToListAsync();

        foreach (var (moduleId, name) in names)
        {
            if (existing.Contains(moduleId)) continue;

            var module = new Module
            {
                Id = moduleId,
                OrganizationId = PreseededOrganizationId,
                NamespaceId = DebugEntityId,
                RunnerId = DebugEntityId,
                Name = name,
                SourceUrl = fixtureUrl,
                SourceRevision = "main",
                SourceSubdirectory = $"modules/{name}",
                SourceType = SourceType.Git,
                SourceRevisionType = SourceRevisionType.Default,
                // The origin needs a threshold: a wave informs an approval decision, so an
                // auto-approved apply creates none.
                ApplyApprovalThreshold =
                    moduleId == DiamondAModuleId || moduleId == DiamondGModuleId ? 1 : null,
                DestroyApprovalThreshold =
                    moduleId == DiamondAModuleId || moduleId == DiamondGModuleId ? 1 : null,
                // Destroying the origin is what a destroy wave reports on, and the gate otherwise
                // refuses it while the Modules reading it still exist.
                WaitForDestroyDependencies =
                    moduleId == DiamondAModuleId || moduleId == DiamondGModuleId
                        ? WaitForDestroyDependencies.Never
                        : WaitForDestroyDependencies.Always,
                CreatedDateTime = DateTime.UtcNow
            };

            module.ModuleSaga = new ModuleSaga
            {
                CorrelationId = moduleId,
                OrganizationId = PreseededOrganizationId,
                RowVersion = [],
                CurrentState = nameof(ModuleStateMachine.Gatekeeping),
                DesiredStateHeadline = DesiredStateHeadline.Applied,
                QueuedDesiredStateHeadline = null
            };

            // The apply that left the output set below. A consumer is held until its upstream has
            // applied, so without this every Module reads as never applied and nothing propagates.
            dbContext.ModuleJobs.Add(new ModuleJob
            {
                Id = Guid.NewGuid(),
                OrganizationId = PreseededOrganizationId,
                ModuleId = moduleId,
                JobType = nameof(ApplyJobSaga),
                Status = ExecutionStatus.Completed,
                ActualStateHeadline = ActualStateHeadline.Applied,
                IsCurrent = null,
                TimestampStart = DateTimeOffset.UtcNow.AddMinutes(-5),
                TimestampEnd = DateTimeOffset.UtcNow.AddMinutes(-5),
                CreatedDateTime = DateTime.UtcNow
            });

            dbContext.Modules.Add(module);
        }

        // The edges, named as the fixture's roots name them: each consumer renames the producer's
        // output to its own variable, which is what makes the rename path real rather than assumed.
        await AddSeededEdge(dbContext, DiamondBModuleId, DiamondAModuleId, "a_id", "from_a");
        await AddSeededEdge(dbContext, DiamondBModuleId, DiamondGModuleId, "g_id", "from_g");
        await AddSeededEdge(dbContext, DiamondCModuleId, DiamondAModuleId, "a_id", "from_a");
        await AddSeededEdge(dbContext, DiamondDModuleId, DiamondBModuleId, "b_id", "from_b");
        await AddSeededEdge(dbContext, DiamondDModuleId, DiamondCModuleId, "c_id", "from_c");

        // The edges that must not be followed: the outputs they name do not change.
        await AddSeededEdge(dbContext, DiamondEModuleId, DiamondAModuleId, "a_other", "from_a_other");
        await AddSeededEdge(dbContext, DiamondFModuleId, DiamondBModuleId, "b_other", "from_b_other");

        // Every diamond Module is seeded as one that has already applied, so each has the output
        // set its committed state holds. That is what lets any of them be applied on its own at
        // any time: a probe is an ordinary apply plus a signals file, and the variables a wave is
        // not predicting resolve from these.
        await AddSeededOutputs(dbContext, DiamondAModuleId,
            ("a_id", "trusting-lab"),
            ("a_other", "honest-meerkat"));

        await AddSeededOutputs(dbContext, DiamondBModuleId,
            ("b_id", "trusting-lab-fleet-owl-tidy-unicorn"),
            ("b_other", "causal-burro"));

        await AddSeededOutputs(dbContext, DiamondCModuleId,
            ("c_id", "trusting-lab-fine-gibbon"));

        await AddSeededOutputs(dbContext, DiamondGModuleId,
            ("g_id", "fleet-owl"));

        await AddSeededOutputs(dbContext, DiamondDModuleId,
            ("d_id", "trusting-lab-fleet-owl-tidy-unicorn-trusting-lab-fine-gibbon-promoted-horse"));

        await AddSeededOutputs(dbContext, DiamondEModuleId,
            ("e_id", "honest-meerkat-suitable-pug"));

        await AddSeededOutputs(dbContext, DiamondFModuleId,
            ("f_id", "causal-burro-flowing-chamois"));
    }

    /// <summary>
    /// One output set per producing Module, holding what the fixture's committed state holds.
    /// </summary>
    protected async Task AddSeededOutputs(
        SnapCdDbContext dbContext,
        Guid moduleId,
        params (string Name, string Value)[] outputs)
    {
        var exists = await dbContext.OutputSets
            .AnyAsync(os => os.ModuleId == moduleId && os.OrganizationId == PreseededOrganizationId);

        if (exists) return;

        var set = new OutputSet
        {
            Id = Guid.NewGuid(),
            OrganizationId = PreseededOrganizationId,
            ModuleId = moduleId,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Checksum = "seeded"
        };

        dbContext.OutputSets.Add(set);

        foreach (var (name, value) in outputs)
            dbContext.Set<LiteralOutput>().Add(new LiteralOutput
            {
                Id = Guid.NewGuid(),
                OrganizationId = PreseededOrganizationId,
                OutputSetId = set.Id,
                Name = name,
                Type = "string",
                Value = value
            });

        await dbContext.SaveChangesAsync();
    }

    protected async Task AddSeededEdge(
        SnapCdDbContext dbContext,
        Guid consumerModuleId,
        Guid producerModuleId,
        string outputName,
        string variableName)
    {
        // The unique index on (ModuleId, InputKind, Name, OrganizationId) refuses a duplicate, so
        // a re-run has to check the table rather than only what this pass has queued.
        var exists = await dbContext.ModuleInputs
            .OfType<ModuleParamFromOutput>()
            .AnyAsync(i =>
                i.ModuleId == consumerModuleId &&
                i.Name == variableName &&
                i.OrganizationId == PreseededOrganizationId);

        if (exists) return;

        dbContext.ModuleInputs.Add(new ModuleParamFromOutput
        {
            Id = Guid.NewGuid(),
            OrganizationId = PreseededOrganizationId,
            ModuleId = consumerModuleId,
            Name = variableName,
            OutputModuleId = producerModuleId,
            OutputName = outputName
        });
    }

    private async Task SeedDebugSecrets(AsyncServiceScope asyncServiceScope)
    {
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<SnapCdDbContext>();

        await CreatePreseededStackSecret(asyncServiceScope, DebugStackSecretId, "debug-stack", "debug-secret-value", DebugEntityId, PreseededOrganizationId);

        var existingNamespaceSecret = await dbContext.Secrets
            .OfType<NamespaceSecret>()
            .FirstOrDefaultAsync(s => s.Id == DebugNamespaceSecretId);
        if (existingNamespaceSecret == null)
        {
            dbContext.Secrets.Add(new NamespaceSecret
            {
                Id = DebugNamespaceSecretId,
                OrganizationId = PreseededOrganizationId,
                NamespaceId = DebugEntityId,
                Name = "debug"
            });
        }
        else
        {
            existingNamespaceSecret.Name = "debug";
            existingNamespaceSecret.NamespaceId = DebugEntityId;
            existingNamespaceSecret.OrganizationId = PreseededOrganizationId;
        }

        var existingModuleSecret = await dbContext.Secrets
            .OfType<ModuleSecret>()
            .FirstOrDefaultAsync(s => s.Id == DebugModuleSecretId);
        if (existingModuleSecret == null)
        {
            dbContext.Secrets.Add(new ModuleSecret
            {
                Id = DebugModuleSecretId,
                OrganizationId = PreseededOrganizationId,
                ModuleId = DebugEntityId,
                Name = "debug"
            });
        }
        else
        {
            existingModuleSecret.Name = "debug";
            existingModuleSecret.ModuleId = DebugEntityId;
            existingModuleSecret.OrganizationId = PreseededOrganizationId;
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task SeedDebugIntegration(AsyncServiceScope asyncServiceScope)
    {
        var dbContext = asyncServiceScope.ServiceProvider.GetRequiredService<SnapCdDbContext>();

        var existing = await dbContext.Integrations.FirstOrDefaultAsync(i => i.Id == DebugIntegrationId);
        if (existing == null)
        {
            dbContext.Integrations.Add(new Integration
            {
                Id = DebugIntegrationId,
                OrganizationId = PreseededOrganizationId,
                Name = "debug-slack",
                IntegrationType = IntegrationType.Slack,
                Enabled = true,
                IsSuppliedToAllModules = true,
                CreatedDateTime = DateTime.UtcNow
            });
        }
        else
        {
            existing.Name = "debug-slack";
            existing.IntegrationType = IntegrationType.Slack;
            existing.Enabled = true;
            existing.IsSuppliedToAllModules = true;
            existing.OrganizationId = PreseededOrganizationId;
        }

        var events = new (Guid Id, IntegrationTrigger Trigger)[]
        {
            (DebugIntegrationEventJobFailedId, IntegrationTrigger.JobFailed),
            (DebugIntegrationEventJobSucceededId, IntegrationTrigger.JobSucceeded),
            (DebugIntegrationEventJobAwaitingApprovalId, IntegrationTrigger.JobAwaitingApproval),
            (DebugIntegrationEventJobCancelledId, IntegrationTrigger.JobCancelled),
            (DebugIntegrationEventMilestoneId, IntegrationTrigger.MissionMilestoneReported),
        };

        foreach (var (id, trigger) in events)
        {
            var existingEvent = await dbContext.OrganizationIntegrationEvents
                .FirstOrDefaultAsync(e => e.Id == id);
            if (existingEvent == null)
            {
                dbContext.OrganizationIntegrationEvents.Add(new OrganizationIntegrationEvent
                {
                    Id = id,
                    OrganizationId = PreseededOrganizationId,
                    IntegrationId = DebugIntegrationId,
                    Trigger = trigger,
                    IsDisabled = false,
                    CreatedDateTime = DateTime.UtcNow
                });
            }
            else
            {
                existingEvent.OrganizationId = PreseededOrganizationId;
                existingEvent.IntegrationId = DebugIntegrationId;
                existingEvent.Trigger = trigger;
                existingEvent.IsDisabled = false;
            }
        }

        await dbContext.SaveChangesAsync();

        var slack = _debugSettings.SlackIntegration;
        var botToken = slack?.BotToken;
        var defaultChannel = slack?.DefaultChannel;
        if (!string.IsNullOrWhiteSpace(botToken) && !string.IsNullOrWhiteSpace(defaultChannel))
        {
            var secretStore = asyncServiceScope.ServiceProvider.GetRequiredService<IntegrationSecretStore>();
            var connectionJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                BotToken = botToken,
                DefaultChannel = defaultChannel
            });
            await secretStore.WriteAsync(PreseededOrganizationId, DebugIntegrationId, connectionJson);
        }
    }

    private async Task SeedConfiguredUsers(AsyncServiceScope asyncServiceScope)
    {
        if (_debugSettings.Users.Count == 0) return;

        var userManager = asyncServiceScope.ServiceProvider.GetRequiredService<UserManager<User>>();

        foreach (var user in _debugSettings.Users)
        {
            await CreatePreseededUser(asyncServiceScope, new UserToPreseed
            {
                Id = user.Id,
                Name = user.Email,
                Password = user.Password,
                OrganizationId = PreseededOrganizationId
            });

            var dbUser = await userManager.FindByNameAsync(user.Email);
            if (dbUser == null) continue;

            await SyncOrganizationRoles(dbUser.Id, PreseededOrganizationId, [OrganizationRole.Owner]);
            if (user.IsSystemAdministrator)
                await GrantSystemAdminRole(dbUser.Id);
        }
    }
}
