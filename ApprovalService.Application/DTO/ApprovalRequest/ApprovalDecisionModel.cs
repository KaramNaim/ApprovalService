using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.DTO;

public class ApprovalDecisionModel
{
    public Guid Id { get; set; }
    public string DecidedByUserId { get; set; } = string.Empty;
    public string DecidedByRole { get; set; } = string.Empty;
    public DecisionType Decision { get; set; }
    public int Level { get; set; }
    public string? Reason { get; set; }
    public DateTime Timestamp { get; set; }
}
