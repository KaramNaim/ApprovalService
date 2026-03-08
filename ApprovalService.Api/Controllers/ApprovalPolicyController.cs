using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ApprovalService.Api.Common;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using PG.Auth.Client.CurrentUser;

namespace ApprovalService.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ApprovalPolicyController(IApprovalPolicyService service, ICurrentUser currentUser) : ControllerBase
{
    private readonly IApprovalPolicyService _service = service;
    private readonly ICurrentUser _currentUser = currentUser;

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> Create(CreateApprovalPolicyModel model, CancellationToken cancellationToken)
    {
        var result = await _service.Create(model, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> Update(UpdateApprovalPolicyModel model, CancellationToken cancellationToken)
    {
        var result = await _service.Update(model, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<IActionResult> GetByEntityType(ApprovalEntityType entityType, CancellationToken cancellationToken)
    {
        var result = await _service.GetByEntityType(entityType, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _service.GetAll(cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<IActionResult> SetActive(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var result = await _service.SetActive(id, isActive, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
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
