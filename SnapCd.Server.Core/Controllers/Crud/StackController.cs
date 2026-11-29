// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using EntityFramework.Exceptions.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SnapCd.Contracts.Constants;
using SnapCd.Contracts.Dto.Stacks;
using SnapCd.Server.Core.Filters;
using SnapCd.Server.Core.Misc.Attributes;
using SnapCd.Server.Core.Misc.Constants;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Services.Secured.Crud;

namespace SnapCd.Server.Core.Controllers.Crud;

public static class StackCustomEndpointNames
{
    public const string GetStackByName = "ByName";
}

[Route(ControllerEndpoints.Stack)]
[DeprecatedRoute("the Namespace routes, where a Stack is a Namespace with no parent")]
[ApiController]
[Authorize("BearerPolicy")]
[OrganizationScopedFeature]
public class StackController(StackService service) : ControllerBase
{
    [HttpPost]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.Create)]
    public async Task<ActionResult<StackReadDto>> Create(Guid organizationId, StackCreateDto dto)
    {
        try
        {
            var created = await service.Create(dto, organizationId);
            return Ok(created);
        }
        catch (UniqueConstraintException e)
        {
            return StatusCode(CustomStatusCodes.Status442EntityAlreadyExists, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpGet]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.Read)]
    public async Task<ActionResult<List<StackReadDto>>> List(Guid organizationId)
    {
        try
        {
            var stacks = await service.List(organizationId);
            return Ok(stacks);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpGet("{id:guid}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.Read)]
    public async Task<ActionResult<StackReadDto>> Get(Guid organizationId, Guid id)
    {
        try
        {
            var stack = await service.Get(id, organizationId);
            return Ok(stack);
        }
        catch (EntityNotFoundException e)
        {
            return StatusCode(CustomStatusCodes.Status441EntityNotFound, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpGet($"{StackCustomEndpointNames.GetStackByName}/{{name}}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.Read)]
    public async Task<ActionResult<StackReadDto>> GetByName(Guid organizationId, string name)
    {
        try
        {
            var stack = await service.GetByName(name, organizationId);
            return Ok(stack);
        }
        catch (EntityNotFoundException e)
        {
            return StatusCode(CustomStatusCodes.Status441EntityNotFound, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpGet("Metadata")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.ReadMetadata)]
    public async Task<ActionResult<List<StackMetadataReadDto>>> ListMetadata(Guid organizationId)
    {
        try
        {
            var stacks = await service.ListMetadata(organizationId);
            return Ok(stacks);
        }
        catch (EntityNotFoundException e)
        {
            return StatusCode(CustomStatusCodes.Status441EntityNotFound, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpGet("Metadata/{id:guid}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.ReadMetadata)]
    public async Task<ActionResult<StackMetadataReadDto>> GetMetadata(Guid organizationId, Guid id)
    {
        try
        {
            var stack = await service.GetMetadata(id, organizationId);
            return Ok(stack);
        }
        catch (EntityNotFoundException e)
        {
            return StatusCode(CustomStatusCodes.Status441EntityNotFound, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpGet("Metadata/ByName/{name}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.ReadMetadata)]
    public async Task<ActionResult<StackMetadataReadDto>> GetMetadataByName(Guid organizationId, string name)
    {
        try
        {
            var stack = await service.GetMetadataByName(name, organizationId);
            return Ok(stack);
        }
        catch (EntityNotFoundException e)
        {
            return StatusCode(CustomStatusCodes.Status441EntityNotFound, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpPut("{id:guid}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.Update)]
    public async Task<ActionResult<StackReadDto>> Update(Guid organizationId, StackUpdateDto dto, Guid id)
    {
        try
        {
            var updated = await service.Update(dto, id, organizationId);
            return Ok(updated);
        }
        catch (EntityNotFoundException e)
        {
            return StatusCode(CustomStatusCodes.Status441EntityNotFound, e.Message);
        }
        catch (UniqueConstraintException e)
        {
            return StatusCode(CustomStatusCodes.Status442EntityAlreadyExists, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpDelete("{id:guid}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.Delete)]
    public async Task<IActionResult> Delete(Guid organizationId, Guid id)
    {
        try
        {
            await service.Delete(id, organizationId);
            return NoContent();
        }
        catch (EntityNotFoundException e)
        {
            return StatusCode(CustomStatusCodes.Status441EntityNotFound, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }
}
