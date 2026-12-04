// SPDX-License-Identifier: LicenseRef-Snap-CD-Source-Available-1.1
// Copyright (c) 2026 Karl Schriek / Schrieksoft.
// No license is granted to use this file, in whole or in part, (a) as training, fine-tuning, retrieval, or
// embedding data for any machine-learning model, or (b) as input to any machine-learning model, agent, or automated
// system for the purpose of producing a derivative work or reimplementation that is not otherwise permitted by the
// Snap CD Source-Available License (including any Competing Product as defined therein). Contact info@snapcd.io
// for terms covering either use.

using Microsoft.AspNetCore.Mvc;
using SnapCd.Contracts.Constants;
using SnapCd.Contracts.Dto.Namespaces;
using SnapCd.Server.Core.Controllers.Crud.Generic;
using SnapCd.Server.Core.Entities.Definition;
using SnapCd.Server.Core.Events.Repository.Organization;
using SnapCd.Server.Core.Misc.Constants;
using SnapCd.Server.Core.Misc.Attributes;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Repositories.Organizations.Nonsecured;
using SnapCd.Server.Core.Repositories.Organizations.Secured;
using SnapCd.Server.Core.Services.Secured.Crud;
using SnapCd.Server.Core.Settings.Repositories;
using SnapCd.Server.Core.Views.Metadata;

namespace SnapCd.Server.Core.Controllers.Crud;

[Route(ControllerEndpoints.Namespace)]
public class NamespaceController : GenericCrudController<
    Namespace, NamespaceMetadata,
    NamespaceCreateDto,
    NamespaceUpdateDto,
    NamespaceReadDto,
    NamespaceMetadataReadDto,
    NamespaceSecuredRepository,
    NamespaceRepository,
    NamespaceService,
    NamespaceCreatedEvent,
    NamespaceUpdatedEvent,
    NamespaceDeletedEvent,
    NamespaceRepositorySettings>
{
    public NamespaceController(NamespaceService service) : base(service)
    {
    }

    [HttpGet("{parentNamespaceId:guid}/{name}")]
    public async Task<IActionResult> Get(Guid organizationId, Guid parentNamespaceId, string name)
    {
        try
        {
            var namespaceDto = await Service.Get(parentNamespaceId, name, organizationId);
            return Ok(namespaceDto);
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

    [HttpGet("Metadata/{parentNamespaceId:guid}/{name}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.ReadMetadata)]
    public async Task<ActionResult<NamespaceMetadataReadDto>> GetMetadata(Guid organizationId, Guid parentNamespaceId, string name)
    {
        try
        {
            return Ok(await Service.GetMetadata(parentNamespaceId, name, organizationId));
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
    public override async Task<ActionResult<List<NamespaceMetadataReadDto>>> ListMetadata(Guid organizationId)
    {
        try
        {
            return Ok(await Service.ListMetadata(organizationId));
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

    [HttpGet("Metadata/ByName/{topLevelName}/{name}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.ReadMetadata)]
    public async Task<ActionResult<NamespaceMetadataReadDto>> GetMetadata(Guid organizationId, string topLevelName, string name)
    {
        try
        {
            return Ok(await Service.GetMetadata(topLevelName, name, organizationId));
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

    [EndpointSummary("Get a single Namespace by its number")]
    [HttpGet("ByNumber/{number:int}")]
    public async Task<ActionResult<NamespaceReadDto>> GetByNumber(Guid organizationId, int number)
    {
        try
        {
            return Ok(await Service.GetByNumber(number, organizationId));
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

    [EndpointSummary("Get a single Namespace by its name and the Namespace it sits in")]
    [HttpGet("ByParent/{parentNamespaceId:guid}/{name}")]
    public async Task<ActionResult<NamespaceReadDto>> GetByParent(Guid organizationId, Guid parentNamespaceId, string name)
    {
        try
        {
            return Ok(await Service.GetByParent(parentNamespaceId, name, organizationId));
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

    [EndpointSummary("Get a single Namespace that sits in no other, by its name")]
    [HttpGet("Root/{name}")]
    public async Task<ActionResult<NamespaceReadDto>> GetRoot(Guid organizationId, string name)
    {
        try
        {
            return Ok(await Service.GetRoot(name, organizationId));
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

    [EndpointSummary("Get the metadata of a single Namespace by its number")]
    [HttpGet("Metadata/ByNumber/{number:int}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.ReadMetadata)]
    public async Task<ActionResult<NamespaceMetadataReadDto>> GetMetadataByNumber(Guid organizationId, int number)
    {
        try
        {
            return Ok(await Service.GetMetadataByNumber(number, organizationId));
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

    [EndpointSummary("Get the metadata of a single Namespace by its name and the Namespace it sits in")]
    [HttpGet("Metadata/ByParent/{parentNamespaceId:guid}/{name}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.ReadMetadata)]
    public async Task<ActionResult<NamespaceMetadataReadDto>> GetMetadataByParent(Guid organizationId, Guid parentNamespaceId, string name)
    {
        try
        {
            return Ok(await Service.GetMetadataByParent(parentNamespaceId, name, organizationId));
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

    [EndpointSummary("Get the metadata of a single Namespace that sits in no other, by its name")]
    [HttpGet("Metadata/Root/{name}")]
    [PermissionSource(Repository = typeof(NamespaceSecuredRepository), Verb = PermissionVerb.ReadMetadata)]
    public async Task<ActionResult<NamespaceMetadataReadDto>> GetRootMetadata(Guid organizationId, string name)
    {
        try
        {
            return Ok(await Service.GetRootMetadata(name, organizationId));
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
