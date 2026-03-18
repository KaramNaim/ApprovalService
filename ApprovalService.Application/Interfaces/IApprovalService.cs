using ApprovalService.Application.Common;
using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using ApprovalService.Application.DTO;

namespace ApprovalService.Application.Interfaces;

public interface IApprovalService
{
    Task<ResponseModel<Guid>> Submit(CreateApprovalRequestModel model, CancellationToken cancellationToken = default);
    Task<ResponseModel<bool>> Approve(ApproveRequestModel model, IUserContext userContext, CancellationToken cancellationToken = default);
    Task<ResponseModel<bool>> Reject(RejectRequestModel model, IUserContext userContext, CancellationToken cancellationToken = default);
    Task<ResponseModel<bool>> Cancel(CancelRequestModel model, IUserContext userContext, CancellationToken cancellationToken = default);
    Task<ResponseModel<ApprovalRequestDetailsModel>> GetById(Guid id, CancellationToken cancellationToken = default);
    Task<ResponseModel<TableResponse<PendingApprovalModel>>> GetPending(ApprovalEntityType? entityType = null, int pageIndex = 0, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<ResponseModel<List<ApprovalHistoryModel>>> GetHistory(Guid approvalRequestId, CancellationToken cancellationToken = default);
    Task<ResponseModel<TableResponse<ApprovalRequestSSRModel>>> GetListSSR(string request, CancellationToken cancellationToken = default);
    Task<ResponseModel<Guid>> AddComment(AddCommentModel model, IUserContext userContext, CancellationToken cancellationToken = default);
    Task<ResponseModel<List<CommentDetailsModel>>> GetComments(Guid approvalRequestId, CancellationToken cancellationToken = default);
    Task<ResponseModel<bool>> Delegate(DelegateRequestModel model, IUserContext userContext, CancellationToken cancellationToken = default);
    Task<ResponseModel<bool>> Reassign(ReassignRequestModel model, IUserContext userContext, CancellationToken cancellationToken = default);
    Task<ResponseModel<BulkOperationResultModel>> BulkApprove(BulkApproveRequestModel model, IUserContext userContext, CancellationToken cancellationToken = default);
    Task<ResponseModel<BulkOperationResultModel>> BulkReject(BulkRejectRequestModel model, IUserContext userContext, CancellationToken cancellationToken = default);
}
