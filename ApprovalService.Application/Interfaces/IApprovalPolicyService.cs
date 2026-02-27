using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using ApprovalService.Application.DTO;

namespace ApprovalService.Application.Interfaces;

public interface IApprovalPolicyService
{
    Task<ResponseModel<Guid>> Create(CreateApprovalPolicyModel model);
    Task<ResponseModel<bool>> Update(UpdateApprovalPolicyModel model);
    Task<ResponseModel<ApprovalPolicyDetailsModel>> GetByEntityType(ApprovalEntityType entityType);
    Task<ResponseModel<List<ApprovalPolicyDetailsModel>>> GetAll();
    Task<ResponseModel<bool>> SetActive(Guid id, bool isActive);
}
