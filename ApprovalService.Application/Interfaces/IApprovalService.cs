using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using ApprovalService.Application.DTO;

namespace ApprovalService.Application.Interfaces;

public interface IApprovalService
{
    Task<ResponseModel<Guid>> Submit(CreateApprovalRequestModel model);
    Task<ResponseModel<bool>> Approve(ApproveRequestModel model);
    Task<ResponseModel<bool>> Reject(RejectRequestModel model);
    Task<ResponseModel<bool>> Cancel(CancelRequestModel model);
    Task<ResponseModel<ApprovalRequestDetailsModel>> GetById(Guid id);
    Task<ResponseModel<TableResponse<PendingApprovalModel>>> GetPending(ApprovalEntityType? entityType = null, int pageIndex = 0, int pageSize = 20);
    Task<ResponseModel<List<ApprovalHistoryModel>>> GetHistory(Guid approvalRequestId);
    Task<ResponseModel<TableResponse<ApprovalRequestSSRModel>>> GetListSSR(string request);
}
