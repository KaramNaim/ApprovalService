using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;

namespace ApprovalService.Domain.Models;

public class ApprovalRequest : BaseEntity
{
    public Guid Id { get; set; }
    public ApprovalEntityType EntityType { get; set; }
    public string EntityId { get; set; }
    public string RequestedByUserId { get; set; }
    public string RequestedByRole { get; set; }
    public string RequestedByIpAddress { get; set; }
    public string RequestedBySessionId { get; set; }
    public ApprovalStatus Status { get; set; }
    public ApprovalMode Mode { get; set; }
    public int RequiredApprovals { get; set; }
    public int CurrentLevel { get; set; }
    public decimal? Amount { get; set; }
    public string Currency { get; set; }
    public string CorrelationId { get; set; }
    public string PolicyVersion { get; set; }
    public string Metadata { get; set; }
    public int EscalationCount { get; set; }
    public DateTime? CompletedAt { get; set; }
    public byte[] RowVersion { get; set; }

    // Navigation
    public ICollection<ApprovalDecision> Decisions { get; set; } = new List<ApprovalDecision>();
    public ICollection<ApprovalComment> Comments { get; set; } = new List<ApprovalComment>();
    public ICollection<ApprovalDelegation> Delegations { get; set; } = new List<ApprovalDelegation>();

    #region Domain Logic

    /// <summary>
    /// Validates and adds an approval decision to this request.
    /// Enforces: maker != checker, no duplicate approvals, terminal state guard, level ordering.
    /// Returns Error.None on success, or a specific error code on failure.
    /// </summary>
    public Error AddDecision(string decidedByUserId, string decidedByRole, DecisionType decision,
        int level, string reason, string ipAddress, string sessionId)
    {
        // Guard: terminal state
        if (IsTerminal)
            return Error.TerminalState;

        // Guard: maker cannot be checker
        if (string.Equals(RequestedByUserId, decidedByUserId, StringComparison.OrdinalIgnoreCase))
            return Error.MakerCheckerViolation;

        // Guard: same user cannot approve twice
        if (Decisions.Any(d => string.Equals(d.DecidedByUserId, decidedByUserId, StringComparison.OrdinalIgnoreCase)))
            return Error.DuplicateApproval;

        // Guard: hierarchy level ordering
        if (Mode == ApprovalMode.Hierarchy && level != CurrentLevel + 1)
            return Error.InvalidStateTransition;

        var approvalDecision = new ApprovalDecision
        {
            Id = Guid.NewGuid(),
            ApprovalRequestId = Id,
            DecidedByUserId = decidedByUserId,
            DecidedByRole = decidedByRole,
            Decision = decision,
            Level = level,
            Reason = reason,
            IpAddress = ipAddress,
            SessionId = sessionId,
            Timestamp = DateTime.UtcNow
        };

        Decisions.Add(approvalDecision);
        ModifiedOn = DateTime.UtcNow;

        EvaluateWorkflow(decision);

        return Error.None;
    }

    /// <summary>
    /// Evaluates the approval workflow after a decision is recorded.
    /// Determines if the request should be finalized based on mode and thresholds.
    /// </summary>
    private void EvaluateWorkflow(DecisionType decision)
    {
        // Any rejection immediately finalizes
        if (decision == DecisionType.Rejected)
        {
            Status = ApprovalStatus.Rejected;
            CompletedAt = DateTime.UtcNow;
            return;
        }

        var approvedCount = Decisions.Count(d => d.Decision == DecisionType.Approved);

        switch (Mode)
        {
            case ApprovalMode.Single:
                if (approvedCount >= 1)
                {
                    Status = ApprovalStatus.Approved;
                    CompletedAt = DateTime.UtcNow;
                }
                break;

            case ApprovalMode.Multi:
                if (approvedCount >= RequiredApprovals)
                {
                    Status = ApprovalStatus.Approved;
                    CompletedAt = DateTime.UtcNow;
                }
                else
                {
                    Status = ApprovalStatus.PartiallyApproved;
                }
                break;

            case ApprovalMode.Hierarchy:
                CurrentLevel++;
                if (CurrentLevel >= RequiredApprovals)
                {
                    Status = ApprovalStatus.Approved;
                    CompletedAt = DateTime.UtcNow;
                }
                else
                {
                    Status = ApprovalStatus.PartiallyApproved;
                }
                break;
        }
    }

    /// <summary>
    /// Transitions the request to Expired state.
    /// Only valid from non-terminal states.
    /// </summary>
    public Error Expire()
    {
        if (IsTerminal)
            return Error.TerminalState;

        Status = ApprovalStatus.Expired;
        CompletedAt = DateTime.UtcNow;
        ModifiedOn = DateTime.UtcNow;

        return Error.None;
    }

    /// <summary>
    /// Cancels the request. Only the original maker can cancel.
    /// Only valid from non-terminal states.
    /// </summary>
    public Error Cancel(string cancelledByUserId)
    {
        if (IsTerminal)
            return Error.TerminalState;

        if (!string.Equals(RequestedByUserId, cancelledByUserId, StringComparison.OrdinalIgnoreCase))
            return Error.OnlyMakerCanCancel;

        Status = ApprovalStatus.Cancelled;
        CompletedAt = DateTime.UtcNow;
        ModifiedOn = DateTime.UtcNow;

        return Error.None;
    }

    /// <summary>
    /// Returns true if the request is in a terminal state.
    /// </summary>
    public bool IsTerminal => Status is ApprovalStatus.Approved
                           or ApprovalStatus.Rejected
                           or ApprovalStatus.Expired
                           or ApprovalStatus.Cancelled;

    #endregion
}
