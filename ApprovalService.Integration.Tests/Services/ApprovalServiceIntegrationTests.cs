using FluentAssertions;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Application.Mapper;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Models;
using ApprovalService.Infrastructure.Context;
using ApprovalService.Integration.Tests.Fixtures;
using NSubstitute;
using ApprovalServiceImpl = ApprovalService.Application.Services.ApprovalService;

namespace ApprovalService.Integration.Tests.Services;

public class ApprovalServiceIntegrationTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly IIntegrationEventPublisher _eventPublisher;
    private readonly ApprovalServiceImpl _sut;

    public ApprovalServiceIntegrationTests()
    {
        _context = TestDbContextFactory.Create();

        var config = TypeAdapterConfig.GlobalSettings;
        config.Scan(typeof(MapsterConfig).Assembly);
        var serviceProvider = Substitute.For<IServiceProvider>();
        var mapper = new ServiceMapper(serviceProvider, config);

        var logger = Substitute.For<ILogger<ApprovalServiceImpl>>();
        _eventPublisher = Substitute.For<IIntegrationEventPublisher>();
        _sut = new ApprovalServiceImpl(_context, mapper, logger, _eventPublisher);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region Submit

    [Fact]
    public async Task Submit_CreatesApprovalRequest_ReturnsId()
    {
        var model = CreateSubmitModel();

        var result = await _sut.Submit(model);

        result.Success.Should().BeTrue();
        result.Result.Should().NotBeEmpty();

        var saved = await _context.ApprovalRequests.FindAsync(result.Result);
        saved.Should().NotBeNull();
        saved!.EntityId.Should().Be(model.EntityId);
        saved.Status.Should().Be(ApprovalStatus.Pending);
    }

    [Fact]
    public async Task Submit_WithPolicy_AppliesPolicyModeAndThreshold()
    {
        var policy = new ApprovalPolicy
        {
            Id = Guid.NewGuid(),
            EntityType = ApprovalEntityType.BulkPayout,
            Mode = ApprovalMode.Multi,
            RequiredApprovals = 3,
            MaxLevel = 3,
            IsActive = true,
            CreatedOn = DateTime.UtcNow
        };
        _context.ApprovalPolicies.Add(policy);
        await _context.SaveChangesAsync();

        var model = CreateSubmitModel();

        var result = await _sut.Submit(model);

        result.Success.Should().BeTrue();
        var saved = await _context.ApprovalRequests.FindAsync(result.Result);
        saved!.Mode.Should().Be(ApprovalMode.Multi);
        saved.RequiredApprovals.Should().Be(3);
    }

    [Fact]
    public async Task Submit_Idempotent_ReturnsSameIdForDuplicateEntity()
    {
        var model = CreateSubmitModel();

        var result1 = await _sut.Submit(model);
        var result2 = await _sut.Submit(model);

        result1.Success.Should().BeTrue();
        result2.Success.Should().BeTrue();
        result2.Result.Should().Be(result1.Result);
    }

    [Fact]
    public async Task Submit_CreatesAuditLog()
    {
        var model = CreateSubmitModel();

        var result = await _sut.Submit(model);

        var logs = _context.ApprovalAuditLogs
            .Where(l => l.ApprovalRequestId == result.Result)
            .ToList();

        logs.Should().HaveCount(1);
        logs[0].Action.Should().Be("Submitted");
        logs[0].PerformedBy.Should().Be(model.RequestedByUserId);
    }

    #endregion

    #region Approve

    [Fact]
    public async Task Approve_SingleMode_FinalizesRequest()
    {
        var submitResult = await _sut.Submit(CreateSubmitModel());
        var approveModel = new ApproveRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-1",
            DecidedByRole = "Approver",
            Level = 1
        };

        var result = await _sut.Approve(approveModel);

        result.Success.Should().BeTrue();

        var saved = await _context.ApprovalRequests.FindAsync(submitResult.Result);
        saved!.Status.Should().Be(ApprovalStatus.Approved);
        saved.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Approve_MakerEqualsChecker_ReturnsMakerCheckerViolation()
    {
        var model = CreateSubmitModel();
        var submitResult = await _sut.Submit(model);

        var approveModel = new ApproveRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = model.RequestedByUserId,
            DecidedByRole = "Approver",
            Level = 1
        };

        var result = await _sut.Approve(approveModel);

        result.Success.Should().BeFalse();
        result.Message.Should().Be(Error.MakerCheckerViolation.ToString());
    }

    [Fact]
    public async Task Approve_WritesAuditLog()
    {
        var submitResult = await _sut.Submit(CreateSubmitModel());
        var approveModel = new ApproveRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-1",
            DecidedByRole = "Approver",
            Level = 1
        };

        await _sut.Approve(approveModel);

        var logs = _context.ApprovalAuditLogs
            .Where(l => l.ApprovalRequestId == submitResult.Result)
            .OrderBy(l => l.PerformedAt)
            .ToList();

        logs.Should().HaveCount(2);
        logs[1].Action.Should().Be("Approved");
    }

    #endregion

    #region Reject

    [Fact]
    public async Task Reject_FinalizesRequestWithRejectedStatus()
    {
        var submitResult = await _sut.Submit(CreateSubmitModel());
        var rejectModel = new RejectRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-1",
            DecidedByRole = "Approver",
            Level = 1,
            Reason = "Suspicious amount"
        };

        var result = await _sut.Reject(rejectModel);

        result.Success.Should().BeTrue();

        var saved = await _context.ApprovalRequests.FindAsync(submitResult.Result);
        saved!.Status.Should().Be(ApprovalStatus.Rejected);
        saved.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Reject_AfterAlreadyApproved_ReturnsTerminalStateError()
    {
        var submitResult = await _sut.Submit(CreateSubmitModel());

        await _sut.Approve(new ApproveRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-1",
            DecidedByRole = "Approver",
            Level = 1
        });

        var rejectResult = await _sut.Reject(new RejectRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-2",
            DecidedByRole = "Approver",
            Level = 1,
            Reason = "Too late"
        });

        rejectResult.Success.Should().BeFalse();
        rejectResult.Message.Should().Be(Error.TerminalState.ToString());
    }

    #endregion

    #region GetById

    [Fact]
    public async Task GetById_ReturnsRequestWithDecisions()
    {
        var submitResult = await _sut.Submit(CreateSubmitModel());

        await _sut.Approve(new ApproveRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-1",
            DecidedByRole = "Approver",
            Level = 1
        });

        var result = await _sut.GetById(submitResult.Result);

        result.Success.Should().BeTrue();
        result.Result.Should().NotBeNull();
        result.Result.Id.Should().Be(submitResult.Result);
        result.Result.Decisions.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetById_WhenNotFound_ReturnsError()
    {
        var result = await _sut.GetById(Guid.NewGuid());

        result.Success.Should().BeFalse();
        result.Message.Should().Be(Error.EntityNotFound.ToString());
    }

    #endregion

    #region GetPending

    [Fact]
    public async Task GetPending_ReturnsOnlyPendingAndPartiallyApproved()
    {
        var model1 = CreateSubmitModel(entityId: "entity-1");
        var model2 = CreateSubmitModel(entityId: "entity-2");
        var submit1 = await _sut.Submit(model1);
        var submit2 = await _sut.Submit(model2);

        await _sut.Approve(new ApproveRequestModel
        {
            ApprovalRequestId = submit1.Result,
            DecidedByUserId = "checker-1",
            DecidedByRole = "Approver",
            Level = 1
        });

        var result = await _sut.GetPending();

        result.Success.Should().BeTrue();
        result.Result.Should().HaveCount(1);
        result.Result[0].Id.Should().Be(submit2.Result);
    }

    [Fact]
    public async Task GetPending_FiltersByEntityType()
    {
        await _sut.Submit(CreateSubmitModel(entityId: "entity-1", entityType: ApprovalEntityType.BulkPayout));
        await _sut.Submit(CreateSubmitModel(entityId: "entity-2", entityType: ApprovalEntityType.WalletAdjustment));

        var result = await _sut.GetPending(ApprovalEntityType.WalletAdjustment);

        result.Success.Should().BeTrue();
        result.Result.Should().HaveCount(1);
        result.Result[0].EntityType.Should().Be(ApprovalEntityType.WalletAdjustment);
    }

    #endregion

    #region GetHistory

    [Fact]
    public async Task GetHistory_ReturnsAuditTrailInOrder()
    {
        var submitResult = await _sut.Submit(CreateSubmitModel());

        await _sut.Approve(new ApproveRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-1",
            DecidedByRole = "Approver",
            Level = 1
        });

        var result = await _sut.GetHistory(submitResult.Result);

        result.Success.Should().BeTrue();
        result.Result.Should().HaveCount(2);
        result.Result[0].Action.Should().Be("Submitted");
        result.Result[1].Action.Should().Be("Approved");
    }

    #endregion

    #region Full Workflow — Multi-Approval

    [Fact]
    public async Task FullWorkflow_MultiMode_RequiresMultipleApprovals()
    {
        _context.ApprovalPolicies.Add(new ApprovalPolicy
        {
            Id = Guid.NewGuid(),
            EntityType = ApprovalEntityType.BulkPayout,
            Mode = ApprovalMode.Multi,
            RequiredApprovals = 2,
            MaxLevel = 2,
            IsActive = true,
            CreatedOn = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        var submitResult = await _sut.Submit(CreateSubmitModel());
        submitResult.Success.Should().BeTrue();

        await _sut.Approve(new ApproveRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-1",
            DecidedByRole = "Approver",
            Level = 1
        });
        var afterFirst = await _context.ApprovalRequests.FindAsync(submitResult.Result);
        afterFirst!.Status.Should().Be(ApprovalStatus.PartiallyApproved);

        await _sut.Approve(new ApproveRequestModel
        {
            ApprovalRequestId = submitResult.Result,
            DecidedByUserId = "checker-2",
            DecidedByRole = "SeniorApprover",
            Level = 1
        });
        var afterSecond = await _context.ApprovalRequests.FindAsync(submitResult.Result);
        afterSecond!.Status.Should().Be(ApprovalStatus.Approved);
        afterSecond.CompletedAt.Should().NotBeNull();
    }

    #endregion

    #region Helpers

    private static CreateApprovalRequestModel CreateSubmitModel(
        string entityId = "entity-123",
        ApprovalEntityType entityType = ApprovalEntityType.BulkPayout) => new()
    {
        EntityType = entityType,
        EntityId = entityId,
        RequestedByUserId = "maker-user-1",
        RequestedByRole = "Maker",
        IpAddress = "127.0.0.1",
        SessionId = "session-1",
        Amount = 5000m,
        Currency = "USD",
        CorrelationId = Guid.NewGuid().ToString()
    };

    #endregion
}
