using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ApprovalService.Application.Common;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Contracts.Events;
using ApprovalService.Domain.Common;
using ApprovalService.Domain.Enums;
using ApprovalService.Domain.Interfaces.Common;
using ApprovalService.Domain.Models;
using Newtonsoft.Json;
using System.Linq.Dynamic.Core;

namespace ApprovalService.Application.Services;

public class ApprovalService : IApprovalService
{
    private readonly IAppDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ApprovalService> _logger;
    private readonly IIntegrationEventPublisher _eventPublisher;
    private readonly IAuditLogWriter _auditLogWriter;
    private readonly IRoutingRuleValidator _routingRuleValidator;

    public ApprovalService(IAppDbContext context, IMapper mapper, ILogger<ApprovalService> logger,
        IIntegrationEventPublisher eventPublisher, IAuditLogWriter auditLogWriter,
        IRoutingRuleValidator routingRuleValidator)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _eventPublisher = eventPublisher;
        _auditLogWriter = auditLogWriter;
        _routingRuleValidator = routingRuleValidator;
    }

    public async Task<ResponseModel<Guid>> Submit(CreateApprovalRequestModel model, CancellationToken cancellationToken = default)
    {
        // Idempotency: check if request already exists for this entity
        var existing = await _context.ApprovalRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.EntityType == model.EntityType
                                   && r.EntityId == model.EntityId
                                   && r.Status != ApprovalStatus.Approved
                                   && r.Status != ApprovalStatus.Rejected
                                   && r.Status != ApprovalStatus.Expired, cancellationToken);

        if (existing != null)
            return ResponseModel<Guid>.IsSuccess(existing.Id, "Approval request already exists.");

        // Policy lookup: match entity type and amount range
        var policyQuery = _context.ApprovalPolicies
            .AsNoTracking()
            .Where(p => p.EntityType == model.EntityType && p.IsActive == true);

        if (model.Amount.HasValue)
        {
            var amount = model.Amount.Value;
            policyQuery = policyQuery.Where(p =>
                (!p.MinAmount.HasValue || p.MinAmount <= amount) &&
                (!p.MaxAmount.HasValue || p.MaxAmount >= amount));
        }

        var policy = await policyQuery.FirstOrDefaultAsync(cancellationToken);

        var request = new ApprovalRequest
        {
            Id = Guid.NewGuid(),
            EntityType = model.EntityType,
            EntityId = model.EntityId,
            RequestedByUserId = model.RequestedByUserId,
            RequestedByRole = model.RequestedByRole,
            RequestedByIpAddress = model.IpAddress ?? string.Empty,
            RequestedBySessionId = model.SessionId ?? string.Empty,
            Status = ApprovalStatus.Pending,
            Mode = policy?.Mode ?? ApprovalMode.Single,
            RequiredApprovals = policy?.RequiredApprovals ?? 1,
            CurrentLevel = 0,
            Amount = model.Amount,
            Currency = model.Currency,
            CorrelationId = model.CorrelationId,
            PolicyVersion = policy?.Id.ToString() ?? "default",
            Metadata = model.Metadata != null ? JsonConvert.SerializeObject(model.Metadata) : null,
            CreatedOn = DateTime.UtcNow,
            IsActive = true
        };

        await _context.ApprovalRequests.AddAsync(request, cancellationToken);

        // Audit log
        await _auditLogWriter.WriteAsync(request.Id, "Submitted", model.RequestedByUserId,
            null, ApprovalStatus.Pending.ToString(),
            $"Approval request submitted for {model.EntityType}/{model.EntityId}",
            model.IpAddress, model.CorrelationId);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Approval request {ApprovalRequestId} submitted for {EntityType}/{EntityId} by {UserId}",
            request.Id, model.EntityType, model.EntityId, model.RequestedByUserId);

        return ResponseModel<Guid>.IsSuccess(request.Id);
    }

    public async Task<ResponseModel<bool>> Approve(ApproveRequestModel model, CancellationToken cancellationToken = default)
    {
        var request = await _context.ApprovalRequests
            .Include(r => r.Decisions)
            .FirstOrDefaultAsync(r => r.Id == model.ApprovalRequestId, cancellationToken);

        if (request == null)
            return ResponseModel<bool>.IsError(Error.EntityNotFound);

        // Routing rule authorization
        var isAuthorized = await _routingRuleValidator.IsAuthorizedAsync(
            request.EntityType, model.Level, model.UserRoles);

        if (!isAuthorized)
        {
            _logger.LogWarning("User {UserId} not authorized to approve request {ApprovalRequestId} at level {Level}",
                model.DecidedByUserId, request.Id, model.Level);
            return ResponseModel<bool>.IsError(Error.ApproverNotAuthorized);
        }

        var previousStatus = request.Status.ToString();
        var result = request.AddDecision(
            model.DecidedByUserId, model.DecidedByRole,
            DecisionType.Approved, model.Level,
            model.Reason, model.IpAddress ?? string.Empty, model.SessionId ?? string.Empty);

        if (result != Error.None)
            return ResponseModel<bool>.IsError(result);

        // Audit log
        await _auditLogWriter.WriteAsync(request.Id, "Approved", model.DecidedByUserId,
            previousStatus, request.Status.ToString(),
            model.Reason, model.IpAddress, request.CorrelationId);

        // Publish event BEFORE SaveChanges so MassTransit Outbox captures it
        // in the same DB transaction — ensuring atomicity (no lost events)
        var metadata = DeserializeMetadata(request.Metadata);

        if (request.Status == ApprovalStatus.Approved)
        {
            await _eventPublisher.PublishAsync(new ApprovalApproved
            {
                ApprovalRequestId = request.Id,
                EntityType = request.EntityType.ToString(),
                EntityId = request.EntityId,
                ApprovedBy = model.DecidedByUserId,
                RequestedByUserId = request.RequestedByUserId,
                Amount = request.Amount,
                Currency = request.Currency,
                Metadata = metadata,
                CorrelationId = request.CorrelationId,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Published ApprovalApproved event for {ApprovalRequestId}", request.Id);
        }
        else if (request.Status == ApprovalStatus.PartiallyApproved)
        {
            var nextLevel = request.Mode == ApprovalMode.Hierarchy ? request.CurrentLevel + 1 : 1;
            var eligibleRoles = await _routingRuleValidator.GetEligibleRolesAsync(request.EntityType, nextLevel);

            await _eventPublisher.PublishAsync(new ApprovalPartiallyApproved
            {
                ApprovalRequestId = request.Id,
                EntityType = request.EntityType.ToString(),
                EntityId = request.EntityId,
                ApprovedBy = model.DecidedByUserId,
                CurrentApprovals = request.Decisions.Count(d => d.Decision == DecisionType.Approved),
                RequiredApprovals = request.RequiredApprovals,
                RequestedByUserId = request.RequestedByUserId,
                Amount = request.Amount,
                Currency = request.Currency,
                Metadata = metadata,
                EligibleApproverRoles = eligibleRoles,
                CorrelationId = request.CorrelationId,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Published ApprovalPartiallyApproved event for {ApprovalRequestId}", request.Id);
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while approving request {ApprovalRequestId}. Another user may have modified it.", request.Id);
            return ResponseModel<bool>.IsError(Error.ConcurrencyConflict);
        }

        _logger.LogInformation("Approval request {ApprovalRequestId} approved by {UserId}. Status: {Status}",
            request.Id, model.DecidedByUserId, request.Status);

        return ResponseModel<bool>.IsSuccess(true);
    }

    public async Task<ResponseModel<bool>> Reject(RejectRequestModel model, CancellationToken cancellationToken = default)
    {
        var request = await _context.ApprovalRequests
            .Include(r => r.Decisions)
            .FirstOrDefaultAsync(r => r.Id == model.ApprovalRequestId, cancellationToken);

        if (request == null)
            return ResponseModel<bool>.IsError(Error.EntityNotFound);

        // Routing rule authorization
        var isAuthorized = await _routingRuleValidator.IsAuthorizedAsync(
            request.EntityType, model.Level, model.UserRoles);

        if (!isAuthorized)
        {
            _logger.LogWarning("User {UserId} not authorized to reject request {ApprovalRequestId} at level {Level}",
                model.DecidedByUserId, request.Id, model.Level);
            return ResponseModel<bool>.IsError(Error.ApproverNotAuthorized);
        }

        var previousStatus = request.Status.ToString();
        var result = request.AddDecision(
            model.DecidedByUserId, model.DecidedByRole,
            DecisionType.Rejected, model.Level,
            model.Reason, model.IpAddress ?? string.Empty, model.SessionId ?? string.Empty);

        if (result != Error.None)
            return ResponseModel<bool>.IsError(result);

        // Audit log
        await _auditLogWriter.WriteAsync(request.Id, "Rejected", model.DecidedByUserId,
            previousStatus, request.Status.ToString(),
            model.Reason, model.IpAddress, request.CorrelationId);

        // Publish event BEFORE SaveChanges so MassTransit Outbox captures it
        // in the same DB transaction — ensuring atomicity (no lost events)
        await _eventPublisher.PublishAsync(new ApprovalRejected
        {
            ApprovalRequestId = request.Id,
            EntityType = request.EntityType.ToString(),
            EntityId = request.EntityId,
            RejectedBy = model.DecidedByUserId,
            Reason = model.Reason ?? string.Empty,
            RequestedByUserId = request.RequestedByUserId,
            Amount = request.Amount,
            Currency = request.Currency,
            Metadata = DeserializeMetadata(request.Metadata),
            CorrelationId = request.CorrelationId,
            Timestamp = DateTime.UtcNow
        });

        _logger.LogInformation("Published ApprovalRejected event for {ApprovalRequestId}", request.Id);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while rejecting request {ApprovalRequestId}. Another user may have modified it.", request.Id);
            return ResponseModel<bool>.IsError(Error.ConcurrencyConflict);
        }

        _logger.LogInformation("Approval request {ApprovalRequestId} rejected by {UserId}. Reason: {Reason}",
            request.Id, model.DecidedByUserId, model.Reason);

        return ResponseModel<bool>.IsSuccess(true);
    }

    public async Task<ResponseModel<bool>> Cancel(CancelRequestModel model, CancellationToken cancellationToken = default)
    {
        var request = await _context.ApprovalRequests
            .FirstOrDefaultAsync(r => r.Id == model.ApprovalRequestId, cancellationToken);

        if (request == null)
            return ResponseModel<bool>.IsError(Error.EntityNotFound);

        var previousStatus = request.Status.ToString();
        var result = request.Cancel(model.CancelledByUserId);

        if (result != Error.None)
            return ResponseModel<bool>.IsError(result);

        // Audit log
        await _auditLogWriter.WriteAsync(request.Id, "Cancelled", model.CancelledByUserId,
            previousStatus, request.Status.ToString(),
            model.Reason, model.IpAddress, request.CorrelationId);

        // Publish event BEFORE SaveChanges so MassTransit Outbox captures it
        await _eventPublisher.PublishAsync(new ApprovalCancelled
        {
            ApprovalRequestId = request.Id,
            EntityType = request.EntityType.ToString(),
            EntityId = request.EntityId,
            CancelledByUserId = model.CancelledByUserId,
            Reason = model.Reason,
            RequestedByUserId = request.RequestedByUserId,
            Amount = request.Amount,
            Currency = request.Currency,
            Metadata = DeserializeMetadata(request.Metadata),
            CorrelationId = request.CorrelationId,
            Timestamp = DateTime.UtcNow
        });

        _logger.LogInformation("Published ApprovalCancelled event for {ApprovalRequestId}", request.Id);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict while cancelling request {ApprovalRequestId}.", request.Id);
            return ResponseModel<bool>.IsError(Error.ConcurrencyConflict);
        }

        _logger.LogInformation("Approval request {ApprovalRequestId} cancelled by {UserId}. Reason: {Reason}",
            request.Id, model.CancelledByUserId, model.Reason);

        return ResponseModel<bool>.IsSuccess(true);
    }

    public async Task<ResponseModel<ApprovalRequestDetailsModel>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var request = await _context.ApprovalRequests
            .AsNoTracking()
            .Include(r => r.Decisions)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (request == null)
            return ResponseModel<ApprovalRequestDetailsModel>.IsError(Error.EntityNotFound);

        var dto = _mapper.Map<ApprovalRequestDetailsModel>(request);
        return ResponseModel<ApprovalRequestDetailsModel>.IsSuccess(dto);
    }

    public async Task<ResponseModel<TableResponse<PendingApprovalModel>>> GetPending(ApprovalEntityType? entityType = null, int pageIndex = 0, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var query = _context.ApprovalRequests
            .AsNoTracking()
            .Include(r => r.Decisions)
            .Where(r => r.Status == ApprovalStatus.Pending || r.Status == ApprovalStatus.PartiallyApproved);

        if (entityType.HasValue)
            query = query.Where(r => r.EntityType == entityType.Value);

        var totalRecords = await query.CountAsync(cancellationToken);
        var requests = await query
            .OrderByDescending(r => r.CreatedOn)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var dtos = _mapper.Map<List<PendingApprovalModel>>(requests);

        return ResponseModel<TableResponse<PendingApprovalModel>>.IsSuccess(
            new TableResponse<PendingApprovalModel>
            {
                Data = dtos,
                TotalRecords = totalRecords
            });
    }

    public async Task<ResponseModel<List<ApprovalHistoryModel>>> GetHistory(Guid approvalRequestId, CancellationToken cancellationToken = default)
    {
        var logs = await _context.ApprovalAuditLogs
            .AsNoTracking()
            .Where(l => l.ApprovalRequestId == approvalRequestId)
            .OrderBy(l => l.PerformedAt)
            .ToListAsync(cancellationToken);

        var dtos = _mapper.Map<List<ApprovalHistoryModel>>(logs);
        return ResponseModel<List<ApprovalHistoryModel>>.IsSuccess(dtos);
    }

    private static readonly HashSet<string> AllowedSortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "CreatedOn", "ModifiedOn", "EntityId", "EntityType", "Status", "Mode",
        "RequestedByUserId", "Amount", "Currency", "CorrelationId"
    };

    public async Task<ResponseModel<TableResponse<ApprovalRequestSSRModel>>> GetListSSR(string request, CancellationToken cancellationToken = default)
    {
        DataTablesRequest<ApprovalRequestFilter>? tableRequest;
        try
        {
            tableRequest = JsonConvert.DeserializeObject<DataTablesRequest<ApprovalRequestFilter>>(request);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Invalid JSON in GetListSSR request");
            return ResponseModel<TableResponse<ApprovalRequestSSRModel>>.IsError(Error.InvalidInput);
        }

        if (tableRequest == null)
            return ResponseModel<TableResponse<ApprovalRequestSSRModel>>.IsError(Error.NullOrEmptyInput);

        var sortColumnName = char.ToUpper(tableRequest.SortCol[0]) + tableRequest.SortCol[1..];
        if (!AllowedSortColumns.Contains(sortColumnName))
        {
            _logger.LogWarning("Invalid sort column requested: {SortColumn}", sortColumnName);
            return ResponseModel<TableResponse<ApprovalRequestSSRModel>>.IsError(Error.InvalidInput);
        }

        var sortDirection = tableRequest.SortDirection;
        var skip = tableRequest.PageIndex * tableRequest.PageSize;
        var take = tableRequest.PageSize;

        var query = _context.ApprovalRequests.AsNoTracking().AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(tableRequest.TableFilter?.QuickSearch))
        {
            var search = tableRequest.TableFilter.QuickSearch;
            query = query.Where(r => r.EntityId.Contains(search)
                                  || r.RequestedByUserId.Contains(search)
                                  || r.CorrelationId.Contains(search));
        }

        if (tableRequest.TableFilter?.EntityType.HasValue == true)
            query = query.Where(r => r.EntityType == tableRequest.TableFilter.EntityType.Value);

        if (tableRequest.TableFilter?.Status.HasValue == true)
            query = query.Where(r => r.Status == tableRequest.TableFilter.Status.Value);

        var count = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy($"{sortColumnName} {sortDirection}")
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        var result = _mapper.Map<List<ApprovalRequestSSRModel>>(items);

        return ResponseModel<TableResponse<ApprovalRequestSSRModel>>.IsSuccess(
            new TableResponse<ApprovalRequestSSRModel>
            {
                Data = result,
                TotalRecords = count
            });
    }

    public async Task<ResponseModel<Guid>> AddComment(AddCommentModel model, CancellationToken cancellationToken = default)
    {
        var exists = await _context.ApprovalRequests
            .AsNoTracking()
            .AnyAsync(r => r.Id == model.ApprovalRequestId, cancellationToken);

        if (!exists)
            return ResponseModel<Guid>.IsError(Error.EntityNotFound);

        var comment = new ApprovalComment
        {
            Id = Guid.NewGuid(),
            ApprovalRequestId = model.ApprovalRequestId,
            UserId = model.UserId,
            Message = model.Message,
            CreatedAt = DateTime.UtcNow
        };

        await _context.ApprovalComments.AddAsync(comment, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Comment {CommentId} added to approval request {ApprovalRequestId} by {UserId}",
            comment.Id, model.ApprovalRequestId, model.UserId);

        return ResponseModel<Guid>.IsSuccess(comment.Id);
    }

    public async Task<ResponseModel<List<CommentDetailsModel>>> GetComments(Guid approvalRequestId, CancellationToken cancellationToken = default)
    {
        var exists = await _context.ApprovalRequests
            .AsNoTracking()
            .AnyAsync(r => r.Id == approvalRequestId, cancellationToken);

        if (!exists)
            return ResponseModel<List<CommentDetailsModel>>.IsError(Error.EntityNotFound);

        var comments = await _context.ApprovalComments
            .AsNoTracking()
            .Where(c => c.ApprovalRequestId == approvalRequestId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDetailsModel
            {
                Id = c.Id,
                ApprovalRequestId = c.ApprovalRequestId,
                UserId = c.UserId,
                Message = c.Message,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return ResponseModel<List<CommentDetailsModel>>.IsSuccess(comments);
    }

    public async Task<ResponseModel<bool>> Delegate(DelegateRequestModel model, CancellationToken cancellationToken = default)
    {
        var request = await _context.ApprovalRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == model.ApprovalRequestId, cancellationToken);

        if (request == null)
            return ResponseModel<bool>.IsError(Error.EntityNotFound);

        if (request.IsTerminal)
            return ResponseModel<bool>.IsError(Error.TerminalState);

        if (string.Equals(model.FromUserId, model.ToUserId, StringComparison.OrdinalIgnoreCase))
            return ResponseModel<bool>.IsError(Error.CannotDelegateToSelf);

        if (string.Equals(request.RequestedByUserId, model.ToUserId, StringComparison.OrdinalIgnoreCase))
            return ResponseModel<bool>.IsError(Error.CannotDelegateToMaker);

        var delegation = new ApprovalDelegation
        {
            Id = Guid.NewGuid(),
            ApprovalRequestId = model.ApprovalRequestId,
            FromUserId = model.FromUserId,
            ToUserId = model.ToUserId,
            Reason = model.Reason,
            DelegatedAt = DateTime.UtcNow
        };

        await _context.ApprovalDelegations.AddAsync(delegation, cancellationToken);

        await _auditLogWriter.WriteAsync(request.Id, "Delegated", model.FromUserId,
            request.Status.ToString(), request.Status.ToString(),
            $"Delegated from {model.FromUserId} to {model.ToUserId}. Reason: {model.Reason}",
            null, request.CorrelationId);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Approval request {ApprovalRequestId} delegated from {FromUserId} to {ToUserId}",
            model.ApprovalRequestId, model.FromUserId, model.ToUserId);

        return ResponseModel<bool>.IsSuccess(true);
    }

    public async Task<ResponseModel<bool>> Reassign(ReassignRequestModel model, CancellationToken cancellationToken = default)
    {
        var request = await _context.ApprovalRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == model.ApprovalRequestId, cancellationToken);

        if (request == null)
            return ResponseModel<bool>.IsError(Error.EntityNotFound);

        if (request.IsTerminal)
            return ResponseModel<bool>.IsError(Error.TerminalState);

        if (string.Equals(request.RequestedByUserId, model.NewApproverUserId, StringComparison.OrdinalIgnoreCase))
            return ResponseModel<bool>.IsError(Error.CannotDelegateToMaker);

        var delegation = new ApprovalDelegation
        {
            Id = Guid.NewGuid(),
            ApprovalRequestId = model.ApprovalRequestId,
            FromUserId = model.ReassignedByUserId,
            ToUserId = model.NewApproverUserId,
            Reason = model.Reason,
            DelegatedAt = DateTime.UtcNow
        };

        await _context.ApprovalDelegations.AddAsync(delegation, cancellationToken);

        await _auditLogWriter.WriteAsync(request.Id, "Reassigned", model.ReassignedByUserId,
            request.Status.ToString(), request.Status.ToString(),
            $"Reassigned to {model.NewApproverUserId}. Reason: {model.Reason}",
            null, request.CorrelationId);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Approval request {ApprovalRequestId} reassigned to {NewApproverUserId} by {ReassignedBy}",
            model.ApprovalRequestId, model.NewApproverUserId, model.ReassignedByUserId);

        return ResponseModel<bool>.IsSuccess(true);
    }

    public async Task<ResponseModel<BulkOperationResultModel>> BulkApprove(BulkApproveRequestModel model, CancellationToken cancellationToken = default)
    {
        var results = new List<BulkOperationItemResult>();

        foreach (var requestId in model.ApprovalRequestIds)
        {
            var approveModel = new ApproveRequestModel
            {
                ApprovalRequestId = requestId,
                DecidedByUserId = model.DecidedByUserId,
                DecidedByRole = model.DecidedByRole,
                Level = model.Level,
                Reason = model.Reason,
                IpAddress = model.IpAddress,
                SessionId = model.SessionId,
                UserRoles = model.UserRoles
            };

            var result = await Approve(approveModel, cancellationToken);

            results.Add(new BulkOperationItemResult
            {
                ApprovalRequestId = requestId,
                Success = result.Success,
                Message = result.Message,
                ErrorCode = result.ErrorCode
            });
        }

        var bulkResult = new BulkOperationResultModel
        {
            TotalRequested = model.ApprovalRequestIds.Count,
            Succeeded = results.Count(r => r.Success),
            Failed = results.Count(r => !r.Success),
            Results = results
        };

        return ResponseModel<BulkOperationResultModel>.IsSuccess(bulkResult);
    }

    public async Task<ResponseModel<BulkOperationResultModel>> BulkReject(BulkRejectRequestModel model, CancellationToken cancellationToken = default)
    {
        var results = new List<BulkOperationItemResult>();

        foreach (var requestId in model.ApprovalRequestIds)
        {
            var rejectModel = new RejectRequestModel
            {
                ApprovalRequestId = requestId,
                DecidedByUserId = model.DecidedByUserId,
                DecidedByRole = model.DecidedByRole,
                Level = model.Level,
                Reason = model.Reason,
                IpAddress = model.IpAddress,
                SessionId = model.SessionId,
                UserRoles = model.UserRoles
            };

            var result = await Reject(rejectModel, cancellationToken);

            results.Add(new BulkOperationItemResult
            {
                ApprovalRequestId = requestId,
                Success = result.Success,
                Message = result.Message,
                ErrorCode = result.ErrorCode
            });
        }

        var bulkResult = new BulkOperationResultModel
        {
            TotalRequested = model.ApprovalRequestIds.Count,
            Succeeded = results.Count(r => r.Success),
            Failed = results.Count(r => !r.Success),
            Results = results
        };

        return ResponseModel<BulkOperationResultModel>.IsSuccess(bulkResult);
    }

    private static Dictionary<string, string>? DeserializeMetadata(string? metadata)
    {
        if (string.IsNullOrEmpty(metadata))
            return null;

        try
        {
            return JsonConvert.DeserializeObject<Dictionary<string, string>>(metadata);
        }
        catch
        {
            return null;
        }
    }
}
