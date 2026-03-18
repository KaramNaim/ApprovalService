#nullable enable
using ApprovalService.Application.Common;

namespace ApprovalService.Integration.Tests.Fixtures;

public class TestUserContext : IUserContext
{
    public string UserId { get; init; } = "test-user";
    public string PrimaryRole { get; init; } = "Approver";
    public string? SessionId { get; init; } = "test-session";
    public string? IpAddress { get; init; } = "127.0.0.1";
    public IReadOnlyList<string> Roles { get; init; } = ["Approver"];
}
