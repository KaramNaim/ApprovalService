using Microsoft.AspNetCore.Mvc;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;

namespace ApprovalService.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ApprovalPolicyController(IApprovalPolicyService service) : ControllerBase
{
    private readonly IApprovalPolicyService _service = service;

    [HttpPost]
    [Route("[action]")]
    public async Task<ResponseModel<Guid>> Create(CreateApprovalPolicyModel model)
        => await _service.Create(model);

    [HttpPost]
    [Route("[action]")]
    public async Task<ResponseModel<bool>> Update(UpdateApprovalPolicyModel model)
        => await _service.Update(model);

    [HttpGet]
    [Route("[action]")]
    public async Task<ResponseModel<ApprovalPolicyDetailsModel>> GetByEntityType(ApprovalEntityType entityType)
        => await _service.GetByEntityType(entityType);

    [HttpGet]
    [Route("[action]")]
    public async Task<ResponseModel<List<ApprovalPolicyDetailsModel>>> GetAll()
        => await _service.GetAll();

    [HttpPost]
    [Route("[action]")]
    public async Task<ResponseModel<bool>> SetActive(Guid id, bool isActive)
        => await _service.SetActive(id, isActive);
}
