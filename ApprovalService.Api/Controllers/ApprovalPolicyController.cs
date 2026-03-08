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
public class ApprovalPolicyController(IApprovalPolicyService service, ICurrentUser currentUser) : ControllerBase
{
    private readonly IApprovalPolicyService _service = service;
    private readonly ICurrentUser _currentUser = currentUser;

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<ResponseModel<Guid>> Create(CreateApprovalPolicyModel model)
        => await _service.Create(model, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString());

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<ResponseModel<bool>> Update(UpdateApprovalPolicyModel model)
        => await _service.Update(model, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString());

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<ResponseModel<ApprovalPolicyDetailsModel>> GetByEntityType(ApprovalEntityType entityType)
        => await _service.GetByEntityType(entityType);

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<ResponseModel<List<ApprovalPolicyDetailsModel>>> GetAll()
        => await _service.GetAll();

    [HttpPost]
    [Route("[action]")]
    [EnableRateLimiting("write")]
    public async Task<ResponseModel<bool>> SetActive(Guid id, bool isActive)
        => await _service.SetActive(id, isActive, _currentUser.UserId!, HttpContext.Connection.RemoteIpAddress?.ToString());

    [HttpGet]
    [Route("[action]")]
    [EnableRateLimiting("read")]
    public async Task<ResponseModel<List<RoutingRuleModel>>> GetRoutingRules(ApprovalEntityType entityType, int? level = null)
        => await _service.GetRoutingRules(entityType, level);
}
