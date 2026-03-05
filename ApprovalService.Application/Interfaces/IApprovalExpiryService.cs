namespace ApprovalService.Application.Interfaces;

public interface IApprovalExpiryService
{
    Task ProcessExpiredRequestsAsync(CancellationToken cancellationToken = default);
}
