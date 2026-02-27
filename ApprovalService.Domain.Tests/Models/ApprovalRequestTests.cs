using FluentAssertions;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Models;

namespace ApprovalService.Domain.Tests.Models;

public class ApprovalRequestTests
{
    #region Helpers

    private static ApprovalRequest CreateRequest(
        ApprovalMode mode = ApprovalMode.Single,
        int requiredApprovals = 1,
        string requestedByUserId = "maker-user-1")
    {
        return new ApprovalRequest
        {
            Id = Guid.NewGuid(),
            EntityType = ApprovalEntityType.BulkPayout,
            EntityId = "entity-123",
            RequestedByUserId = requestedByUserId,
            RequestedByRole = "Maker",
            RequestedByIpAddress = "127.0.0.1",
            RequestedBySessionId = "session-1",
            Status = ApprovalStatus.Pending,
            Mode = mode,
            RequiredApprovals = requiredApprovals,
            CurrentLevel = 0,
            CorrelationId = Guid.NewGuid().ToString(),
            CreatedOn = DateTime.UtcNow,
            IsActive = true
        };
    }

    #endregion

    #region AddDecision — Happy Path

    [Fact]
    public void AddDecision_SingleMode_ApprovesAndFinalizes()
    {
        var request = CreateRequest(ApprovalMode.Single);

        var result = request.AddDecision("checker-user-1", "Approver", DecisionType.Approved, 1, "Looks good", "10.0.0.1", "session-2");

        result.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.Approved);
        request.CompletedAt.Should().NotBeNull();
        request.Decisions.Should().HaveCount(1);
    }

    [Fact]
    public void AddDecision_MultiMode_PartiallyApprovedUntilThresholdMet()
    {
        var request = CreateRequest(ApprovalMode.Multi, requiredApprovals: 3);

        var result1 = request.AddDecision("checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");
        var result2 = request.AddDecision("checker-2", "Approver", DecisionType.Approved, 1, null, "10.0.0.2", "s2");

        result1.Should().Be(Error.None);
        result2.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.PartiallyApproved);
        request.CompletedAt.Should().BeNull();
        request.Decisions.Should().HaveCount(2);
    }

    [Fact]
    public void AddDecision_MultiMode_FinalizesWhenThresholdMet()
    {
        var request = CreateRequest(ApprovalMode.Multi, requiredApprovals: 2);

        request.AddDecision("checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");
        var result = request.AddDecision("checker-2", "Approver", DecisionType.Approved, 1, null, "10.0.0.2", "s2");

        result.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.Approved);
        request.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public void AddDecision_HierarchyMode_AdvancesLevelAndFinalizesAtThreshold()
    {
        var request = CreateRequest(ApprovalMode.Hierarchy, requiredApprovals: 3);

        var r1 = request.AddDecision("checker-1", "Level1", DecisionType.Approved, 1, null, "10.0.0.1", "s1");
        r1.Should().Be(Error.None);
        request.CurrentLevel.Should().Be(1);
        request.Status.Should().Be(ApprovalStatus.PartiallyApproved);

        var r2 = request.AddDecision("checker-2", "Level2", DecisionType.Approved, 2, null, "10.0.0.2", "s2");
        r2.Should().Be(Error.None);
        request.CurrentLevel.Should().Be(2);

        var r3 = request.AddDecision("checker-3", "Level3", DecisionType.Approved, 3, null, "10.0.0.3", "s3");
        r3.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.Approved);
        request.CompletedAt.Should().NotBeNull();
    }

    #endregion

    #region AddDecision — Rejection

    [Fact]
    public void AddDecision_RejectionImmediatelyFinalizes_SingleMode()
    {
        var request = CreateRequest(ApprovalMode.Single);

        var result = request.AddDecision("checker-1", "Approver", DecisionType.Rejected, 1, "Not authorized", "10.0.0.1", "s1");

        result.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.Rejected);
        request.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public void AddDecision_RejectionImmediatelyFinalizes_MultiMode()
    {
        var request = CreateRequest(ApprovalMode.Multi, requiredApprovals: 3);

        // First approval succeeds
        request.AddDecision("checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");

        // Second decision is a rejection — should immediately finalize
        var result = request.AddDecision("checker-2", "Approver", DecisionType.Rejected, 1, "Suspicious", "10.0.0.2", "s2");

        result.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.Rejected);
        request.CompletedAt.Should().NotBeNull();
    }

    #endregion

    #region AddDecision — Maker-Checker Violation

    [Fact]
    public void AddDecision_MakerCannotBeChecker_ReturnsMakerCheckerViolation()
    {
        var request = CreateRequest(requestedByUserId: "user-A");

        var result = request.AddDecision("user-A", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");

        result.Should().Be(Error.MakerCheckerViolation);
        request.Decisions.Should().BeEmpty();
        request.Status.Should().Be(ApprovalStatus.Pending);
    }

    [Fact]
    public void AddDecision_MakerCheckerCheck_IsCaseInsensitive()
    {
        var request = CreateRequest(requestedByUserId: "User-A");

        var result = request.AddDecision("user-a", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");

        result.Should().Be(Error.MakerCheckerViolation);
    }

    #endregion

    #region AddDecision — Duplicate Approval

    [Fact]
    public void AddDecision_SameUserCannotApproveTwice_ReturnsDuplicateApproval()
    {
        var request = CreateRequest(ApprovalMode.Multi, requiredApprovals: 3);

        request.AddDecision("checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");
        var result = request.AddDecision("checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s2");

        result.Should().Be(Error.DuplicateApproval);
        request.Decisions.Should().HaveCount(1);
    }

    [Fact]
    public void AddDecision_DuplicateCheck_IsCaseInsensitive()
    {
        var request = CreateRequest(ApprovalMode.Multi, requiredApprovals: 3);

        request.AddDecision("Checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");
        var result = request.AddDecision("checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s2");

        result.Should().Be(Error.DuplicateApproval);
    }

    #endregion

    #region AddDecision — Terminal State Guard

    [Theory]
    [InlineData(ApprovalStatus.Approved)]
    [InlineData(ApprovalStatus.Rejected)]
    [InlineData(ApprovalStatus.Expired)]
    public void AddDecision_TerminalState_ReturnsTerminalStateError(ApprovalStatus terminalStatus)
    {
        var request = CreateRequest();
        request.Status = terminalStatus;

        var result = request.AddDecision("checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");

        result.Should().Be(Error.TerminalState);
        request.Decisions.Should().BeEmpty();
    }

    #endregion

    #region AddDecision — Hierarchy Level Ordering

    [Fact]
    public void AddDecision_HierarchyMode_WrongLevel_ReturnsInvalidStateTransition()
    {
        var request = CreateRequest(ApprovalMode.Hierarchy, requiredApprovals: 3);

        // Current level is 0, so next should be 1, not 2
        var result = request.AddDecision("checker-1", "Level2", DecisionType.Approved, 2, null, "10.0.0.1", "s1");

        result.Should().Be(Error.InvalidStateTransition);
        request.Decisions.Should().BeEmpty();
    }

    [Fact]
    public void AddDecision_HierarchyMode_CorrectLevelSequence_Succeeds()
    {
        var request = CreateRequest(ApprovalMode.Hierarchy, requiredApprovals: 2);

        var r1 = request.AddDecision("checker-1", "Level1", DecisionType.Approved, 1, null, "10.0.0.1", "s1");
        var r2 = request.AddDecision("checker-2", "Level2", DecisionType.Approved, 2, null, "10.0.0.2", "s2");

        r1.Should().Be(Error.None);
        r2.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.Approved);
    }

    #endregion

    #region Expire

    [Fact]
    public void Expire_FromPendingState_SetsExpired()
    {
        var request = CreateRequest();

        var result = request.Expire();

        result.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.Expired);
        request.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public void Expire_FromPartiallyApproved_SetsExpired()
    {
        var request = CreateRequest(ApprovalMode.Multi, requiredApprovals: 3);
        request.AddDecision("checker-1", "Approver", DecisionType.Approved, 1, null, "10.0.0.1", "s1");
        request.Status.Should().Be(ApprovalStatus.PartiallyApproved);

        var result = request.Expire();

        result.Should().Be(Error.None);
        request.Status.Should().Be(ApprovalStatus.Expired);
    }

    [Theory]
    [InlineData(ApprovalStatus.Approved)]
    [InlineData(ApprovalStatus.Rejected)]
    [InlineData(ApprovalStatus.Expired)]
    public void Expire_FromTerminalState_ReturnsTerminalStateError(ApprovalStatus terminalStatus)
    {
        var request = CreateRequest();
        request.Status = terminalStatus;

        var result = request.Expire();

        result.Should().Be(Error.TerminalState);
    }

    #endregion

    #region IsTerminal

    [Theory]
    [InlineData(ApprovalStatus.Approved, true)]
    [InlineData(ApprovalStatus.Rejected, true)]
    [InlineData(ApprovalStatus.Expired, true)]
    [InlineData(ApprovalStatus.Pending, false)]
    [InlineData(ApprovalStatus.PartiallyApproved, false)]
    [InlineData(ApprovalStatus.Submitted, false)]
    public void IsTerminal_ReturnsCorrectValue(ApprovalStatus status, bool expectedTerminal)
    {
        var request = CreateRequest();
        request.Status = status;

        request.IsTerminal.Should().Be(expectedTerminal);
    }

    #endregion

    #region Decision Creates Correct Record

    [Fact]
    public void AddDecision_CreatesDecisionWithCorrectFields()
    {
        var request = CreateRequest();

        request.AddDecision("checker-1", "SeniorApprover", DecisionType.Approved, 1, "All good", "192.168.1.1", "session-xyz");

        var decision = request.Decisions.Single();
        decision.Id.Should().NotBeEmpty();
        decision.ApprovalRequestId.Should().Be(request.Id);
        decision.DecidedByUserId.Should().Be("checker-1");
        decision.DecidedByRole.Should().Be("SeniorApprover");
        decision.Decision.Should().Be(DecisionType.Approved);
        decision.Level.Should().Be(1);
        decision.Reason.Should().Be("All good");
        decision.IpAddress.Should().Be("192.168.1.1");
        decision.SessionId.Should().Be("session-xyz");
        decision.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    #endregion
}
