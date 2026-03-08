using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using ApprovalService.Application.DTO;

namespace ApprovalService.Application.Interfaces;

public interface IApprovalPolicyService
{
    Task<ResponseModel<Guid>> Create(CreateApprovalPolicyModel model, string performedBy, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<ResponseModel<bool>> Update(UpdateApprovalPolicyModel model, string performedBy, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<ResponseModel<ApprovalPolicyDetailsModel>> GetByEntityType(ApprovalEntityType entityType, CancellationToken cancellationToken = default);
    Task<ResponseModel<List<ApprovalPolicyDetailsModel>>> GetAll(CancellationToken cancellationToken = default);
    Task<ResponseModel<bool>> SetActive(Guid id, bool isActive, string performedBy, string? ipAddress = null, CancellationToken cancellationToken = default);
    Task<ResponseModel<List<RoutingRuleModel>>> GetRoutingRules(ApprovalEntityType entityType, int? level = null, CancellationToken cancellationToken = default);
}
