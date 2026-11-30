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
using SnapCd.Contracts.Dto.RoleAssignments.Base;
using SnapCd.Server.Core.Filters;
using SnapCd.Server.Core.Misc.Constants;
using SnapCd.Server.Core.Misc.Exceptions;
using SnapCd.Server.Core.Services.Secured.Crud.RoleAssignment;
using SnapCd.Server.Core.Misc.Helpers;
using SnapCd.Contracts;

namespace SnapCd.Server.Core.Controllers.Crud;

[Route(ControllerEndpoints.OrganizationRoleAssignment)]
[ApiController]
[Authorize("BearerPolicy")]
[OrganizationScopedIAM]
public class OrganizationRoleAssignmentController : ControllerBase
{
    protected readonly OrganizationRoleAssignmentService Service;

    public OrganizationRoleAssignmentController(OrganizationRoleAssignmentService service)
    {
        Service = service;
    }

    /// <summary>One Warning header for each deprecated role name in the response, RFC 7234 code 299.</summary>
    private void WarnOfDeprecatedRoles(params OrganizationRole[] roles)
    {
        foreach (var role in roles.Distinct().Where(DeprecatedOrganizationRoles.IsDeprecated))
            Response.Headers.Append("Warning", $"299 - \"{DeprecatedOrganizationRoles.Warning(role)}\"");
    }

    [HttpPost]
    public virtual async Task<ActionResult<OrganizationRoleAssignmentReadDto>> Create(Guid organizationId, OrganizationRoleAssignmentReadDto dto)
    {
        try
        {
            var createdEntity = await Service.Create(dto, organizationId);
            WarnOfDeprecatedRoles(createdEntity.RoleName);
            return Ok(createdEntity);
        }
        catch (UniqueConstraintException e)
        {
            return StatusCode(CustomStatusCodes.Status442EntityAlreadyExists, e.Message);
        }
        catch (PrincipalNotAuthorizedException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (ArgumentException e)
        {
            return StatusCode(StatusCodes.Status400BadRequest, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpGet]
    public virtual async Task<ActionResult<List<OrganizationRoleAssignmentReadDto>>> List(Guid organizationId)
    {
        try
        {
            var entities = await Service.List(organizationId);
            WarnOfDeprecatedRoles(entities.Select(e => e.RoleName).ToArray());
            return Ok(entities);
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
    public virtual async Task<ActionResult<OrganizationRoleAssignmentReadDto>> Get(Guid organizationId, Guid id)
    {
        try
        {
            var entity = await Service.Get(id, organizationId);
            WarnOfDeprecatedRoles(entity.RoleName);
            return Ok(entity);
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
    public virtual async Task<ActionResult<OrganizationRoleAssignmentReadDto>> Update(Guid organizationId, OrganizationRoleAssignmentUpdateDto dto, Guid id)
    {
        try
        {
            var updatedEntity = await Service.Update(dto, id, organizationId);
            WarnOfDeprecatedRoles(updatedEntity.RoleName);
            return Ok(updatedEntity);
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
        catch (InvalidOperationException e)
        {
            return StatusCode(StatusCodes.Status400BadRequest, e.Message);
        }
        catch (ArgumentException e)
        {
            return StatusCode(StatusCodes.Status400BadRequest, e.Message);
        }
        catch (Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, e.Message);
        }
    }

    [HttpDelete("{id:guid}")]
    public virtual async Task<IActionResult> Delete(Guid organizationId, Guid id)
    {
        try
        {
            await Service.Delete(id, organizationId);
            return NoContent();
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