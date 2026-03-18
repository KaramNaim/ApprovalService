#nullable enable
using ApprovalService.Application.Common;

namespace ApprovalService.Api.Common;

public class HttpUserContext : IUserContext
{
    public string UserId { get; init; } = string.Empty;
    public string PrimaryRole { get; init; } = string.Empty;
    public string? SessionId { get; init; }
    public string? IpAddress { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = [];
}
