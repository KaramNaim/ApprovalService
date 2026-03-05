using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class CreateApprovalRequestModel
{
    public ApprovalEntityType EntityType { get; set; }
    public string EntityId { get; set; } = string.Empty;
    public string RequestedByUserId { get; set; } = string.Empty;
    public string RequestedByRole { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? SessionId { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public Dictionary<string, string>? Metadata { get; set; }
}
