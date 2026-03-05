using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class ApprovalRequestFilter
{
    public string? QuickSearch { get; set; }
    public ApprovalEntityType? EntityType { get; set; }
    public ApprovalStatus? Status { get; set; }
}
