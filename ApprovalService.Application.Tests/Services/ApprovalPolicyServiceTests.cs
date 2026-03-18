using FluentAssertions;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using ApprovalService.Application.Common;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Services;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Interfaces.Common;
using NSubstitute;

namespace ApprovalService.Application.Tests.Services;

public class ApprovalPolicyServiceTests
{
    private readonly IAppDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ApprovalPolicyService> _logger;
    private readonly IPolicyAuditLogWriter _auditLogWriter;
    private readonly ApprovalPolicyService _sut;
    private readonly IUserContext _userContext = new TestUserContext();

    public ApprovalPolicyServiceTests()
    {
        _context = Substitute.For<IAppDbContext>();
        _mapper = Substitute.For<IMapper>();
        _logger = Substitute.For<ILogger<ApprovalPolicyService>>();
        _auditLogWriter = Substitute.For<IPolicyAuditLogWriter>();
        _sut = new ApprovalPolicyService(_context, _mapper, _logger, _auditLogWriter);
    }

    [Fact]
    public async Task Update_WhenPolicyNotFound_ReturnsEntityNotFoundError()
    {
        var model = new UpdateApprovalPolicyModel
        {
            Id = Guid.NewGuid(),
            Mode = ApprovalMode.Multi,
            RequiredApprovals = 3,
            MaxLevel = 3
        };

        var dbSet = TestDbSetFactory.CreateMockDbSet(new List<Domain.Models.ApprovalPolicy>());
        _context.ApprovalPolicies.Returns(dbSet);

        var result = await _sut.Update(model, _userContext);

        result.Success.Should().BeFalse();
        result.Message.Should().Be(Error.EntityNotFound.ToString());
    }

    [Fact]
    public async Task SetActive_WhenPolicyNotFound_ReturnsEntityNotFoundError()
    {
        var dbSet = TestDbSetFactory.CreateMockDbSet(new List<Domain.Models.ApprovalPolicy>());
        _context.ApprovalPolicies.Returns(dbSet);

        var result = await _sut.SetActive(Guid.NewGuid(), true, _userContext);

        result.Success.Should().BeFalse();
        result.Message.Should().Be(Error.EntityNotFound.ToString());
    }
}
