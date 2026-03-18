#nullable enable
using FluentAssertions;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging;
using ApprovalService.Application.Common;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Interfaces.Common;
using ApprovalService.Domain.Models;
using NSubstitute;
using ApprovalServiceImpl = ApprovalService.Application.Services.ApprovalService;

namespace ApprovalService.Application.Tests.Services;

public class ApprovalServiceTests
{
    private readonly IAppDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ApprovalServiceImpl> _logger;
    private readonly IIntegrationEventPublisher _eventPublisher;
    private readonly IAuditLogWriter _auditLogWriter;
    private readonly IRoutingRuleValidator _routingRuleValidator;
    private readonly ApprovalServiceImpl _sut;

    public ApprovalServiceTests()
    {
        _context = Substitute.For<IAppDbContext>();
        _mapper = Substitute.For<IMapper>();
        _logger = Substitute.For<ILogger<ApprovalServiceImpl>>();
        _eventPublisher = Substitute.For<IIntegrationEventPublisher>();
        _auditLogWriter = Substitute.For<IAuditLogWriter>();
        _routingRuleValidator = Substitute.For<IRoutingRuleValidator>();
        _routingRuleValidator.IsAuthorizedAsync(Arg.Any<ApprovalEntityType>(), Arg.Any<int>(), Arg.Any<IReadOnlyList<string>>())
            .Returns(true);
        _sut = new ApprovalServiceImpl(_context, _mapper, _logger, _eventPublisher, _auditLogWriter, _routingRuleValidator);
    }

    #region Approve

    [Fact]
    public async Task Approve_WhenRequestNotFound_ReturnsEntityNotFoundError()
    {
        var model = new ApproveRequestModel
        {
            ApprovalRequestId = Guid.NewGuid(),
            Level = 1
        };
        var userContext = new TestUserContext { UserId = "checker-1" };

        var dbSet = TestDbSetFactory.CreateMockDbSet(new List<ApprovalRequest>());
        _context.ApprovalRequests.Returns(dbSet);

        var result = await _sut.Approve(model, userContext);

        result.Success.Should().BeFalse();
        result.Message.Should().Be(Error.EntityNotFound.ToString());
    }

    [Fact]
    public async Task Approve_WhenMakerEqualsChecker_ReturnsMakerCheckerViolation()
    {
        var requestId = Guid.NewGuid();
        var request = new ApprovalRequest
        {
            Id = requestId,
            RequestedByUserId = "user-A",
            Status = ApprovalStatus.Pending,
            Mode = ApprovalMode.Single,
            RequiredApprovals = 1,
            CurrentLevel = 0,
            Decisions = new List<ApprovalDecision>()
        };

        var model = new ApproveRequestModel
        {
            ApprovalRequestId = requestId,
            Level = 1
        };
        var userContext = new TestUserContext { UserId = "user-A", PrimaryRole = "Approver" };

        var dbSet = TestDbSetFactory.CreateMockDbSet(new List<ApprovalRequest> { request });
        _context.ApprovalRequests.Returns(dbSet);

        var result = await _sut.Approve(model, userContext);

        result.Success.Should().BeFalse();
        result.Message.Should().Be(Error.MakerCheckerViolation.ToString());
    }

    #endregion

    #region Reject

    [Fact]
    public async Task Reject_WhenRequestNotFound_ReturnsEntityNotFoundError()
    {
        var model = new RejectRequestModel
        {
            ApprovalRequestId = Guid.NewGuid(),
            Level = 1,
            Reason = "Not authorized"
        };
        var userContext = new TestUserContext { UserId = "checker-1" };

        var dbSet = TestDbSetFactory.CreateMockDbSet(new List<ApprovalRequest>());
        _context.ApprovalRequests.Returns(dbSet);

        var result = await _sut.Reject(model, userContext);

        result.Success.Should().BeFalse();
        result.Message.Should().Be(Error.EntityNotFound.ToString());
    }

    #endregion
}
