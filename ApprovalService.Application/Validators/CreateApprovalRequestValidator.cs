using System.Text.Json;
using FluentValidation;
using ApprovalService.Application.DTO;

namespace ApprovalService.Application.Validators;

public class CreateApprovalRequestValidator : AbstractValidator<CreateApprovalRequestModel>
{
    private const int MaxMetadataKeys = 50;
    private const int MaxMetadataBytes = 65_536; // 64 KB

    public CreateApprovalRequestValidator()
    {
        RuleFor(x => x.EntityId)
            .NotEmpty().WithMessage("EntityId is required.");

        RuleFor(x => x.RequestedByUserId)
            .NotEmpty().WithMessage("RequestedByUserId is required.");

        RuleFor(x => x.RequestedByRole)
            .NotEmpty().WithMessage("RequestedByRole is required.");

        RuleFor(x => x.CorrelationId)
            .NotEmpty().WithMessage("CorrelationId is required.");

        RuleFor(x => x.Currency)
            .Length(3).WithMessage("Currency must be a 3-character ISO 4217 code.")
            .When(x => x.Amount.HasValue);

        RuleFor(x => x.Amount)
            .GreaterThanOrEqualTo(0).WithMessage("Amount cannot be negative.")
            .When(x => x.Amount.HasValue);

        RuleFor(x => x.Metadata)
            .Must(m => m!.Count <= MaxMetadataKeys)
            .WithMessage($"Metadata cannot exceed {MaxMetadataKeys} entries.")
            .Must(m => JsonSerializer.SerializeToUtf8Bytes(m).Length <= MaxMetadataBytes)
            .WithMessage($"Metadata cannot exceed {MaxMetadataBytes / 1024} KB when serialized.")
            .When(x => x.Metadata != null && x.Metadata.Count > 0);
    }
}
