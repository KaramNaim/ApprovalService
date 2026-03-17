using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ApprovalService.Api.Common;
using ApprovalService.Api.Common.Authorization;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using PG.Authentication.Client.CurrentUser;
using PG.Authorization.Client.Attributes;

namespace ApprovalService.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ApprovalPolicyController(IApprovalPolicyService service, ICurrentUser currentUser) : ControllerBase
{
    private readonly IApprovalPolicyService _service = service;
    private readonly ICurrentUser _currentUser = currentUser;

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.PolicyCreate)]
    public async Task<IActionResult> Create(CreateApprovalPolicyModel model, CancellationToken cancellationToken)
    {
        var result = await _service.Create(model, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.PolicyUpdate)]
    public async Task<IActionResult> Update(UpdateApprovalPolicyModel model, CancellationToken cancellationToken)
    {
        var result = await _service.Update(model, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    [RequirePermission(ApprovalPermissions.PolicyRead)]
    public async Task<IActionResult> GetByEntityType(ApprovalEntityType entityType, CancellationToken cancellationToken)
    {
        var result = await _service.GetByEntityType(entityType, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    [RequirePermission(ApprovalPermissions.PolicyList)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _service.GetAll(cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.PolicyManage)]
    public async Task<IActionResult> SetActive(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var result = await _service.SetActive(id, isActive, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    [RequirePermission(ApprovalPermissions.PolicyReadRules)]
    public async Task<IActionResult> GetRoutingRules(ApprovalEntityType entityType, int? level = null, CancellationToken cancellationToken = default)
    {
        var result = await _service.GetRoutingRules(entityType, level, cancellationToken);
        return ToActionResult(result);
    }

    private IActionResult ToActionResult<T>(ResponseModel<T> response)
    {
        if (response.Success)
            return Ok(response);

        var statusCode = ErrorStatusCodeMap.ToHttpStatusCode((Error)response.ErrorCode);
        return StatusCode(statusCode, response);
    }
}
