using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ApprovalService.Application.Common;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Interfaces.Common;
using ApprovalService.Domain.Models;


namespace ApprovalService.Application.Services;

public class ApprovalPolicyService : IApprovalPolicyService
{
    private readonly IAppDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ApprovalPolicyService> _logger;
    private readonly IPolicyAuditLogWriter _auditLogWriter;

    public ApprovalPolicyService(IAppDbContext context, IMapper mapper, ILogger<ApprovalPolicyService> logger,
        IPolicyAuditLogWriter auditLogWriter)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _auditLogWriter = auditLogWriter;
    }

    public async Task<ResponseModel<Guid>> Create(CreateApprovalPolicyModel model, IUserContext userContext, CancellationToken cancellationToken = default)
    {
        // Check for overlapping active policy with same entity type and amount range
        var overlapping = await _context.ApprovalPolicies
            .AsNoTracking()
            .Where(p => p.EntityType == model.EntityType && p.IsActive == true)
            .Where(p =>
                (!p.MinAmount.HasValue || !model.MaxAmount.HasValue || p.MinAmount < model.MaxAmount) &&
                (!p.MaxAmount.HasValue || !model.MinAmount.HasValue || p.MaxAmount > model.MinAmount))
            .AnyAsync(cancellationToken);

        if (overlapping)
            return ResponseModel<Guid>.IsError(Error.DuplicateEntry);

        var policy = _mapper.Map<ApprovalPolicy>(model);
        policy.Id = Guid.NewGuid();
        policy.IsActive = true;
        policy.CreatedOn = DateTime.UtcNow;
        policy.CreatedBy = Guid.TryParse(userContext.UserId, out var createdByGuid) ? createdByGuid : null;

        // Map routing rules
        foreach (var rule in model.RoutingRules)
        {
            policy.RoutingRules.Add(new ApprovalRoutingRule
            {
                Id = Guid.NewGuid(),
                ApprovalPolicyId = policy.Id,
                ApprovalLevel = rule.ApprovalLevel,
                AllowedRole = rule.AllowedRole,
                CreatedOn = DateTime.UtcNow,
                IsActive = true
            });
        }

        await _context.ApprovalPolicies.AddAsync(policy, cancellationToken);

        await _auditLogWriter.WriteAsync(policy.Id, "Created", userContext.UserId, null, policy, userContext.IpAddress);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Approval policy {PolicyId} created for {EntityType} by {PerformedBy}", policy.Id, model.EntityType, userContext.UserId);

        return ResponseModel<Guid>.IsSuccess(policy.Id);
    }

    public async Task<ResponseModel<bool>> Update(UpdateApprovalPolicyModel model, IUserContext userContext, CancellationToken cancellationToken = default)
    {
        var policy = await _context.ApprovalPolicies
            .Include(p => p.RoutingRules)
            .FirstOrDefaultAsync(p => p.Id == model.Id, cancellationToken);

        if (policy == null)
            return ResponseModel<bool>.IsError(Error.EntityNotFound);

        var previousState = SnapshotPolicy(policy);

        policy.Mode = model.Mode;
        policy.RequiredApprovals = model.RequiredApprovals;
        policy.MaxLevel = model.MaxLevel;
        policy.MinAmount = model.MinAmount;
        policy.MaxAmount = model.MaxAmount;
        policy.EscalationThresholdHours = model.EscalationThresholdHours;
        policy.ModifiedOn = DateTime.UtcNow;
        policy.ModifiedBy = Guid.TryParse(userContext.UserId, out var modifiedByGuid) ? modifiedByGuid : null;

        // Replace routing rules
        _context.ApprovalRoutingRules.RemoveRange(policy.RoutingRules);
        foreach (var rule in model.RoutingRules)
        {
            policy.RoutingRules.Add(new ApprovalRoutingRule
            {
                Id = Guid.NewGuid(),
                ApprovalPolicyId = policy.Id,
                ApprovalLevel = rule.ApprovalLevel,
                AllowedRole = rule.AllowedRole,
                CreatedOn = DateTime.UtcNow,
                IsActive = true
            });
        }

        await _auditLogWriter.WriteAsync(policy.Id, "Updated", userContext.UserId, previousState, policy, userContext.IpAddress);

        await _context.SaveChangesAsync(cancellationToken);

        return ResponseModel<bool>.IsSuccess(true);
    }

    public async Task<ResponseModel<ApprovalPolicyDetailsModel>> GetByEntityType(ApprovalEntityType entityType, CancellationToken cancellationToken = default)
    {
        var policy = await _context.ApprovalPolicies
            .AsNoTracking()
            .Include(p => p.RoutingRules)
            .FirstOrDefaultAsync(p => p.EntityType == entityType && p.IsActive == true, cancellationToken);

        if (policy == null)
            return ResponseModel<ApprovalPolicyDetailsModel>.IsError(Error.EntityNotFound);

        var dto = _mapper.Map<ApprovalPolicyDetailsModel>(policy);
        return ResponseModel<ApprovalPolicyDetailsModel>.IsSuccess(dto);
    }

    public async Task<ResponseModel<List<ApprovalPolicyDetailsModel>>> GetAll(CancellationToken cancellationToken = default)
    {
        var policies = await _context.ApprovalPolicies
            .AsNoTracking()
            .Include(p => p.RoutingRules)
            .OrderBy(p => p.EntityType)
            .ToListAsync(cancellationToken);

        var dtos = _mapper.Map<List<ApprovalPolicyDetailsModel>>(policies);
        return ResponseModel<List<ApprovalPolicyDetailsModel>>.IsSuccess(dtos);
    }

    public async Task<ResponseModel<bool>> SetActive(Guid id, bool isActive, IUserContext userContext, CancellationToken cancellationToken = default)
    {
        var policy = await _context.ApprovalPolicies.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (policy == null)
            return ResponseModel<bool>.IsError(Error.EntityNotFound);

        var previousState = SnapshotPolicy(policy);

        policy.IsActive = isActive;
        policy.ModifiedOn = DateTime.UtcNow;
        policy.ModifiedBy = Guid.TryParse(userContext.UserId, out var modifiedByGuid) ? modifiedByGuid : null;

        var action = isActive ? "Activated" : "Deactivated";
        await _auditLogWriter.WriteAsync(policy.Id, action, userContext.UserId, previousState, policy, userContext.IpAddress);

        await _context.SaveChangesAsync(cancellationToken);

        return ResponseModel<bool>.IsSuccess(true);
    }

    public async Task<ResponseModel<List<RoutingRuleModel>>> GetRoutingRules(ApprovalEntityType entityType, int? level = null, CancellationToken cancellationToken = default)
    {
        var query = _context.ApprovalRoutingRules
            .AsNoTracking()
            .Where(r => r.Policy.EntityType == entityType && r.Policy.IsActive == true);

        if (level.HasValue)
            query = query.Where(r => r.ApprovalLevel == level.Value);

        var rules = await query
            .OrderBy(r => r.ApprovalLevel)
            .ThenBy(r => r.AllowedRole)
            .Select(r => new RoutingRuleModel
            {
                ApprovalLevel = r.ApprovalLevel,
                AllowedRole = r.AllowedRole
            })
            .ToListAsync(cancellationToken);

        return ResponseModel<List<RoutingRuleModel>>.IsSuccess(rules);
    }

    private static ApprovalPolicy SnapshotPolicy(ApprovalPolicy policy) => new()
    {
        EntityType = policy.EntityType,
        Mode = policy.Mode,
        RequiredApprovals = policy.RequiredApprovals,
        MaxLevel = policy.MaxLevel,
        MinAmount = policy.MinAmount,
        MaxAmount = policy.MaxAmount,
        EscalationThresholdHours = policy.EscalationThresholdHours,
        IsActive = policy.IsActive,
        RoutingRules = policy.RoutingRules.Select(r => new ApprovalRoutingRule
        {
            ApprovalLevel = r.ApprovalLevel,
            AllowedRole = r.AllowedRole
        }).ToList()
    };
}
