#nullable enable
namespace ApprovalService.Application.Common;

public interface IUserContext
{
    string UserId { get; }
    string PrimaryRole { get; }
    string? SessionId { get; }
    string? IpAddress { get; }
    IReadOnlyList<string> Roles { get; }
}
