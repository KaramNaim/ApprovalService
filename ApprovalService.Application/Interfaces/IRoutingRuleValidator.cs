using ApprovalService.Domain.Enums;

namespace ApprovalService.Application.Interfaces;

public interface IRoutingRuleValidator
{
    Task<bool> IsAuthorizedAsync(ApprovalEntityType entityType, int level, IReadOnlyList<string> userRoles);
    Task<List<string>> GetEligibleRolesAsync(ApprovalEntityType entityType, int level);
}
