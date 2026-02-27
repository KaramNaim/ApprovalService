using FluentValidation;
using ApprovalService.Application.DTO;

namespace ApprovalService.Application.Validators;

public class CreateApprovalRequestValidator : AbstractValidator<CreateApprovalRequestModel>
{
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
    }
}
