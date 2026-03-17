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
public class ApprovalController(IApprovalService service, ICurrentUser currentUser) : ControllerBase
{
    private readonly IApprovalService _service = service;
    private readonly ICurrentUser _currentUser = currentUser;

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.RequestApprove)]
    public async Task<IActionResult> Approve(ApproveRequestModel model, CancellationToken cancellationToken)
    {
        model.DecidedByUserId = _currentUser.UserId!;
        model.DecidedByRole = _currentUser.Roles.FirstOrDefault() ?? string.Empty;
        model.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        model.SessionId = _currentUser.SessionId;
        model.UserRoles = _currentUser.Roles.ToList();
        var result = await _service.Approve(model, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.RequestReject)]
    public async Task<IActionResult> Reject(RejectRequestModel model, CancellationToken cancellationToken)
    {
        model.DecidedByUserId = _currentUser.UserId!;
        model.DecidedByRole = _currentUser.Roles.FirstOrDefault() ?? string.Empty;
        model.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        model.SessionId = _currentUser.SessionId;
        model.UserRoles = _currentUser.Roles.ToList();
        var result = await _service.Reject(model, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.RequestCancel)]
    public async Task<IActionResult> Cancel(CancelRequestModel model, CancellationToken cancellationToken)
    {
        model.CancelledByUserId = _currentUser.UserId!;
        model.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _service.Cancel(model, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    [RequirePermission(ApprovalPermissions.RequestRead)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _service.GetById(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    [RequirePermission(ApprovalPermissions.RequestListPending)]
    public async Task<IActionResult> GetPending(ApprovalEntityType? entityType = null, int pageIndex = 0, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _service.GetPending(entityType, pageIndex, pageSize, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    [RequirePermission(ApprovalPermissions.RequestReadHistory)]
    public async Task<IActionResult> GetHistory(Guid approvalRequestId, CancellationToken cancellationToken)
    {
        var result = await _service.GetHistory(approvalRequestId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    [RequirePermission(ApprovalPermissions.RequestList)]
    public async Task<IActionResult> GetListSSR(string request, CancellationToken cancellationToken)
    {
        var result = await _service.GetListSSR(request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.RequestComment)]
    public async Task<IActionResult> AddComment(AddCommentModel model, CancellationToken cancellationToken)
    {
        model.UserId = _currentUser.UserId!;
        var result = await _service.AddComment(model, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    [RequirePermission(ApprovalPermissions.RequestReadComments)]
    public async Task<IActionResult> GetComments(Guid approvalRequestId, CancellationToken cancellationToken)
    {
        var result = await _service.GetComments(approvalRequestId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.RequestDelegate)]
    public async Task<IActionResult> Delegate(DelegateRequestModel model, CancellationToken cancellationToken)
    {
        model.FromUserId = _currentUser.UserId!;
        var result = await _service.Delegate(model, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.RequestReassign)]
    public async Task<IActionResult> Reassign(ReassignRequestModel model, CancellationToken cancellationToken)
    {
        model.ReassignedByUserId = _currentUser.UserId!;
        var result = await _service.Reassign(model, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.RequestBulkApprove)]
    public async Task<IActionResult> BulkApprove(BulkApproveRequestModel model, CancellationToken cancellationToken)
    {
        model.DecidedByUserId = _currentUser.UserId!;
        model.DecidedByRole = _currentUser.Roles.FirstOrDefault() ?? string.Empty;
        model.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        model.SessionId = _currentUser.SessionId ?? string.Empty;
        model.UserRoles = _currentUser.Roles.ToList();
        var result = await _service.BulkApprove(model, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    [RequirePermission(ApprovalPermissions.RequestBulkReject)]
    public async Task<IActionResult> BulkReject(BulkRejectRequestModel model, CancellationToken cancellationToken)
    {
        model.DecidedByUserId = _currentUser.UserId!;
        model.DecidedByRole = _currentUser.Roles.FirstOrDefault() ?? string.Empty;
        model.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        model.SessionId = _currentUser.SessionId ?? string.Empty;
        model.UserRoles = _currentUser.Roles.ToList();
        var result = await _service.BulkReject(model, cancellationToken);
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
