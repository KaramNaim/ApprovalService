using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using PG.Auth.Client.CurrentUser;

namespace ApprovalService.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ApprovalController(IApprovalService service, ICurrentUser currentUser) : ControllerBase
{
    private readonly IApprovalService _service = service;
    private readonly ICurrentUser _currentUser = currentUser;

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<ResponseModel<bool>> Approve(ApproveRequestModel model)
    {
        model.DecidedByUserId = _currentUser.UserId!;
        model.DecidedByRole = _currentUser.Roles.FirstOrDefault() ?? string.Empty;
        model.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        model.SessionId = _currentUser.SessionId;
        model.UserRoles = _currentUser.Roles.ToList();
        return await _service.Approve(model);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<ResponseModel<bool>> Reject(RejectRequestModel model)
    {
        model.DecidedByUserId = _currentUser.UserId!;
        model.DecidedByRole = _currentUser.Roles.FirstOrDefault() ?? string.Empty;
        model.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        model.SessionId = _currentUser.SessionId;
        model.UserRoles = _currentUser.Roles.ToList();
        return await _service.Reject(model);
    }

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<ResponseModel<bool>> Cancel(CancelRequestModel model)
    {
        model.CancelledByUserId = _currentUser.UserId!;
        model.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        return await _service.Cancel(model);
    }

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<ResponseModel<ApprovalRequestDetailsModel>> GetById(Guid id)
        => await _service.GetById(id);

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<ResponseModel<TableResponse<PendingApprovalModel>>> GetPending(ApprovalEntityType? entityType = null, int pageIndex = 0, int pageSize = 20)
        => await _service.GetPending(entityType, pageIndex, pageSize);

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<ResponseModel<List<ApprovalHistoryModel>>> GetHistory(Guid approvalRequestId)
        => await _service.GetHistory(approvalRequestId);

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<ResponseModel<TableResponse<ApprovalRequestSSRModel>>> GetListSSR(string request)
        => await _service.GetListSSR(request);
}
