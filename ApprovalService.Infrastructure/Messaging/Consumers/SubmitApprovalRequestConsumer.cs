using MassTransit;
using Microsoft.Extensions.Logging;
using ApprovalService.Application.DTO;
using ApprovalService.Application.Interfaces;
using ApprovalService.Contracts.Commands;
using ApprovalService.Contracts.Events;
using ApprovalService.Domain.Enums;

namespace ApprovalService.Infrastructure.Messaging.Consumers;

public class SubmitApprovalRequestConsumer : IConsumer<SubmitApprovalRequest>
{
    private readonly IApprovalService _approvalService;
    private readonly ILogger<SubmitApprovalRequestConsumer> _logger;

    public SubmitApprovalRequestConsumer(IApprovalService approvalService, ILogger<SubmitApprovalRequestConsumer> logger)
    {
        _approvalService = approvalService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SubmitApprovalRequest> context)
    {
        var message = context.Message;

        _logger.LogInformation("Consuming SubmitApprovalRequest for {EntityType}/{EntityId}, CorrelationId: {CorrelationId}",
            message.EntityType, message.EntityId, message.CorrelationId);

        if (!Enum.TryParse<ApprovalEntityType>(message.EntityType, out var entityType))
        {
            _logger.LogError("Unknown EntityType: {EntityType}. Message will be moved to error queue.", message.EntityType);
            throw new ArgumentException($"Unknown EntityType: '{message.EntityType}'.");
        }

        var model = new CreateApprovalRequestModel
        {
            EntityType = entityType,
            EntityId = message.EntityId,
            RequestedByUserId = message.RequestedBy,
            RequestedByRole = message.RequestedByRole,
            Amount = message.Amount,
            Currency = message.Currency,
            CorrelationId = message.CorrelationId
        };

        var result = await _approvalService.Submit(model);

        if (result.Success)
        {
            await context.Publish(new ApprovalRequested
            {
                ApprovalRequestId = result.Result,
                EntityType = message.EntityType,
                EntityId = message.EntityId,
                RequestedBy = message.RequestedBy,
                CorrelationId = message.CorrelationId,
                Timestamp = DateTime.UtcNow
            });
        }
    }
}
