// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using SnapCd.Contracts.Dto.Modules;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Mappers;

namespace SnapCd.Server.Core.Tests.Tests.NestedNamespaces;

/// <summary>
/// A client that still sends the three switches under their old names has them honoured, on create
/// and on update. The old names are never sent back, so a client that reads and then writes what it
/// read is not held to a value it did not choose.
/// </summary>
public class ModuleDeprecatedFieldTests
{
    [Fact]
    public void A_switch_sent_under_its_old_name_is_kept_on_create()
    {
        var entity = ModuleMapper.ToEntity(new ModuleCreateDto
        {
            IgnoreNamespaceExtraFiles = true, IgnoreNamespaceFlags = true, IgnoreNamespaceHooks = true
        }, Guid.NewGuid());

        Assert.True(entity.IgnoreInheritedExtraFiles);
        Assert.True(entity.IgnoreInheritedFlags);
        Assert.True(entity.IgnoreInheritedHooks);
    }

    [Fact]
    public void A_switch_sent_under_its_old_name_is_kept_on_update_in_both_directions()
    {
        var entity = new Module { IgnoreInheritedFlags = true };

        ModuleMapper.UpdateEntity(entity, new ModuleUpdateDto { IgnoreNamespaceHooks = true, IgnoreNamespaceFlags = false });

        Assert.True(entity.IgnoreInheritedHooks);
        Assert.False(entity.IgnoreInheritedFlags);
        Assert.False(entity.IgnoreInheritedExtraFiles);
    }

    [Fact]
    public void A_switch_sent_under_its_new_name_alone_is_kept()
    {
        var entity = new Module();

        ModuleMapper.UpdateEntity(entity, new ModuleUpdateDto { IgnoreInheritedHooks = true });

        Assert.True(entity.IgnoreInheritedHooks);
    }

    [Fact]
    public void The_old_names_are_not_returned()
    {
        var dto = ModuleMapper.ToDto(new Module { IgnoreInheritedHooks = true });

        Assert.True(dto.IgnoreInheritedHooks);
        Assert.Null(dto.IgnoreNamespaceHooks);
    }
}

/// <summary>Each of the seven inheritance switches on a Module is carried in from the API and back out.</summary>
public class ModuleSwitchMappingTests
{
    private static readonly System.Reflection.PropertyInfo[] Switches = typeof(ModuleCreateDto).GetProperties()
        .Where(p => p.Name.StartsWith("IgnoreInherited")).ToArray();

    [Fact]
    public void Every_switch_is_carried_on_create_on_update_and_on_read()
    {
        Assert.Equal(7, Switches.Length);

        foreach (var property in Switches)
        {
            var create = new ModuleCreateDto();
            property.SetValue(create, true);
            var created = ModuleMapper.ToEntity(create, Guid.NewGuid());
            Assert.True((bool)typeof(Module).GetProperty(property.Name)!.GetValue(created)!, $"{property.Name} on create");

            var update = new ModuleUpdateDto();
            property.SetValue(update, true);
            var updated = new Module();
            ModuleMapper.UpdateEntity(updated, update);
            Assert.True((bool)typeof(Module).GetProperty(property.Name)!.GetValue(updated)!, $"{property.Name} on update");

            Assert.True((bool)property.GetValue(ModuleMapper.ToDto(updated))!, $"{property.Name} on read");
        }
    }
}
