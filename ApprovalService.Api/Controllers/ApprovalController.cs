using Microsoft.AspNetCore.Mvc;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;

namespace ApprovalService.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ApprovalController(IApprovalService service) : ControllerBase
{
    private readonly IApprovalService _service = service;

    [HttpPost]
    [Route("[action]")]
    public async Task<ResponseModel<bool>> Approve(ApproveRequestModel model)
        => await _service.Approve(model);

    [HttpPost]
    [Route("[action]")]
    public async Task<ResponseModel<bool>> Reject(RejectRequestModel model)
        => await _service.Reject(model);

    [HttpGet]
    [Route("[action]")]
    public async Task<ResponseModel<ApprovalRequestDetailsModel>> GetById(Guid id)
        => await _service.GetById(id);

    [HttpGet]
    [Route("[action]")]
    public async Task<ResponseModel<TableResponse<PendingApprovalModel>>> GetPending(ApprovalEntityType? entityType = null, int pageIndex = 0, int pageSize = 20)
        => await _service.GetPending(entityType, pageIndex, pageSize);

    [HttpGet]
    [Route("[action]")]
    public async Task<ResponseModel<List<ApprovalHistoryModel>>> GetHistory(Guid approvalRequestId)
        => await _service.GetHistory(approvalRequestId);

    [HttpGet]
    [Route("[action]")]
    public async Task<ResponseModel<TableResponse<ApprovalRequestSSRModel>>> GetListSSR(string request)
        => await _service.GetListSSR(request);
}
