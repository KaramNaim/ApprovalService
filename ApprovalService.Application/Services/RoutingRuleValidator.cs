using Microsoft.EntityFrameworkCore;
using ApprovalService.Application.Interfaces;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Interfaces.Common;

namespace ApprovalService.Application.Services;

public class RoutingRuleValidator : IRoutingRuleValidator
{
    private readonly IAppDbContext _context;

    public RoutingRuleValidator(IAppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsAuthorizedAsync(ApprovalEntityType entityType, int level, IReadOnlyList<string> userRoles)
    {
        // Check if any routing rules exist for this entity type's active policy
        var hasAnyRules = await _context.ApprovalRoutingRules
            .AsNoTracking()
            .AnyAsync(r => r.Policy.EntityType == entityType && r.Policy.IsActive == true);

        // No rules configured = open (backward compatible with existing policies)
        if (!hasAnyRules)
            return true;

        if (userRoles.Count == 0)
            return false;

        // Check if the user has a matching role for this level
        return await _context.ApprovalRoutingRules
            .AsNoTracking()
            .AnyAsync(r => r.Policy.EntityType == entityType
                        && r.Policy.IsActive == true
                        && r.ApprovalLevel == level
                        && userRoles.Contains(r.AllowedRole));
    }

    public async Task<List<string>> GetEligibleRolesAsync(ApprovalEntityType entityType, int level)
    {
        return await _context.ApprovalRoutingRules
            .AsNoTracking()
            .Where(r => r.Policy.EntityType == entityType
                     && r.Policy.IsActive == true
                     && r.ApprovalLevel == level)
            .Select(r => r.AllowedRole)
            .Distinct()
            .ToListAsync();
    }
}
